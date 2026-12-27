namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// UserDeactivated is the only participant change that is not coordinated synchronously with Scheduling: School and
/// Vehicle eligibility reductions are rejected by the gates while future bookings exist (FUTURE_LESSONS_EXIST). Admission
/// already denies new work for an inactive user; this consumer surfaces existing future bookings to administrators.
/// </summary>
public sealed class LessonReviewService(
    IUnitOfWork unitOfWork,
    ILessonRepository lessonRepository,
    IAssessmentAppointmentRepository assessmentAppointmentRepository,
    ILessonReviewRepository lessonReviewRepository,
    IIntegrationInboxRepository integrationInboxRepository,
    ISchoolManagementClient schoolManagementClient,
    IUserManagementClient userManagementClient,
    IReservationAuthority authority,
    TimeProvider clock
) : ILessonReviewService
{
    public const string Reason = "ParticipantDeactivated";
    private static readonly TimeSpan Horizon = TimeSpan.FromDays(5 * 366);

    public async Task<DeactivationOutcome> ConsumeUserDeactivatedAsync(
        UserDeactivatedEvent message,
        CancellationToken ct
    )
    {
        if (
            message.EventId == Guid.Empty
            || message.UserId == Guid.Empty
            || message.UserRevision < 1
            || message.Fingerprint is not { Length: 64 }
        )
        {
            throw new BadRequestException(FailureReasons.InvalidEvent);
        }

        await using (await unitOfWork.BeginSharedTransactionAsync(false, ct))
        {
            var prior = await integrationInboxRepository.FindAsync(message.EventId, ct);
            if (prior is not null)
            {
                return prior.Fingerprint == message.Fingerprint
                    ? new(prior.Outcome, prior.ReviewsRaised)
                    : throw new ConflictException(FailureReasons.EventIdReused);
            }
        }
        var user = await userManagementClient.UserProfilesAsync(message.UserId, ct);
        if (user.UserId != message.UserId)
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidUserEvidence);
        }

        if (user.Revision < message.UserRevision)
        {
            throw new ServiceUnavailableException(FailureReasons.OwnerRevisionNotVisible);
        }

        var raised = 0;
        string outcome;
        Guid[] teachers = user.TeacherId is Guid teacher ? [teacher] : [],
            students = user.StudentId is Guid student ? [student] : [];
        if (user.Status != "Inactive")
        {
            outcome = "UserActive";
        }
        else if (teachers.Length + students.Length == 0)
        {
            outcome = "NoRoleProfiles";
        }
        else
        {
            var now = clock.GetUtcNow();
            var affected = (await authority.ReadAsync(Guid.Empty, students, now, now + Horizon, ct, teachers, []))
                .Where(x => teachers.Contains(x.TeacherId) || x.StudentIds.Any(students.Contains))
                .ToArray();
            foreach (var school in affected.GroupBy(x => x.SchoolId))
            {
                await using var schoolTransaction = await unitOfWork.BeginTransactionAsync(school.Key, true, ct);
                var existing = (await lessonReviewRepository.ListBySourceEventAsync(message.EventId, ct))
                    .Select(x => (x.TargetKind, x.TargetId))
                    .ToHashSet();
                foreach (
                    var booking in school.Where(x =>
                        !existing.Contains(
                            (x.IsAssessment ? ReviewTargetKinds.AssessmentAppointment : ReviewTargetKinds.Lesson, x.Id)
                        )
                    )
                )
                {
                    var scheduled = booking.IsAssessment
                        ? await assessmentAppointmentRepository.FindScheduledEndingAfterAsync(
                            school.Key,
                            booking.Id,
                            now,
                            ct
                        )
                            is not null
                        : await lessonRepository.FindScheduledEndingAfterAsync(school.Key, booking.Id, now, ct)
                            is not null;
                    if (!scheduled)
                    {
                        continue;
                    }

                    lessonReviewRepository.Add(
                        new LessonReview
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = school.Key,
                            TargetKind = booking.IsAssessment
                                ? ReviewTargetKinds.AssessmentAppointment
                                : ReviewTargetKinds.Lesson,
                            TargetId = booking.Id,
                            ReasonCode = Reason,
                            SubjectRole = teachers.Contains(booking.TeacherId)
                                ? ReviewSubjectRoles.Teacher
                                : ReviewSubjectRoles.Student,
                            SubjectUserId = message.UserId,
                            SourceEventId = message.EventId,
                            RaisedAt = now,
                        }
                    );
                    raised++;
                }
                await schoolTransaction.CommitAsync(ct);
            }
            outcome = raised > 0 ? "ReviewsRaised" : "NoFutureBookings";
        }
        await using var transaction = await unitOfWork.BeginSharedTransactionAsync(true, ct);
        var concurrent = await integrationInboxRepository.FindAsync(message.EventId, ct);
        if (concurrent is not null)
        {
            return new(concurrent.Outcome, concurrent.ReviewsRaised);
        }

        integrationInboxRepository.Add(
            new IntegrationInbox
            {
                EventId = message.EventId,
                Producer = "user",
                EventType = "UserDeactivated",
                Fingerprint = message.Fingerprint,
                Outcome = outcome,
                ReviewsRaised = raised,
                ProcessedAt = clock.GetUtcNow(),
            }
        );
        await transaction.CommitAsync(ct);
        return new(outcome, raised);
    }

    public async Task<LessonReviewDto[]> ListAsync(
        Guid school,
        bool includeResolved,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        await Administrator(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var rows = await lessonReviewRepository.ListAsync(school, includeResolved, ct);
        return rows.OrderBy(x => x.RaisedAt).ThenBy(x => x.Id).Select(LessonReviewMappings.ToDto).ToArray();
    }

    public async Task<LessonReviewDto> ResolveAsync(
        Guid school,
        Guid review,
        ResolveLessonReviewCommand request,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var note = request.Note?.Trim() ?? "";
        if (note.Length is < 1 or > 500)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        await Administrator(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        var row = await lessonReviewRepository.FindAsync(school, review, ct)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        if (row.ResolvedAt is not null)
        {
            return row.ResolvedByUserId == actor.UserId && row.ResolutionNote == note
                ? LessonReviewMappings.ToDto(row)
                : throw new ConflictException(FailureReasons.ReviewAlreadyResolved);
        }

        row.ResolvedAt = SchedulingRules.NotBefore(clock.GetUtcNow(), row.RaisedAt);
        row.ResolvedByUserId = actor.UserId;
        row.ResolutionNote = note;
        await transaction.CommitAsync(ct);
        return LessonReviewMappings.ToDto(row);
    }

    private async Task Administrator(Guid school, SchedulingActor actor, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        SchedulingRules.Fresh(actor, now);
        var access = await schoolManagementClient.AccessAsync(school, actor, ct);
        if (
            !access.Allowed
            || !access.Administrator
            || access.ActingUserId != actor.UserId
            || access.SchoolId != school
            || access.ValidUntil <= now
        )
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
    }
}
