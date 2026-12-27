namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// Appointments for assessments: booking, reading and cancelling.
/// </summary>
public sealed class AssessmentAppointmentService(
    IUnitOfWork unitOfWork,
    IAssessmentAppointmentRepository assessmentAppointmentRepository,
    IReservationClaimRepository reservationClaimRepository,
    ISchedulingAccessService accessService,
    ILessonPlacementService placementService,
    ISchedulingOperationService operationService,
    ISchoolManagementClient schoolManagementClient,
    IVehicleManagementClient vehicleManagementClient,
    ILearningTrackingClient learningTrackingClient,
    TimeProvider clock
) : IAssessmentAppointmentService
{
    public async Task<AssessmentAppointmentDto> CreateAsync(
        CreateAssessmentAppointmentCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<AssessmentAppointmentDto>(
            request.SchoolId,
            operation,
            OperationActions.CreateAssessment,
            null,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var access = await accessService.RequireAdministratorAsync(request.SchoolId, actor, ct);
        SchedulingRules.Reason(request.Reason);
        SchedulingRules.Id(request.EnrollmentId);
        SchedulingRules.Id(request.AssessmentDefinitionVersionId);
        SchedulingRules.Id(request.ReadinessEvaluationId);
        SchedulingRules.Id(request.TeacherId);
        SchedulingRules.Id(request.BranchId);
        var evidence = await learningTrackingClient.AssessmentAsync(request, actor, ct);
        if (
            evidence.SchoolId != request.SchoolId
            || evidence.EnrollmentId != request.EnrollmentId
            || evidence.AssessmentDefinitionVersionId != request.AssessmentDefinitionVersionId
            || evidence.ReadinessEvaluationId != request.ReadinessEvaluationId
            || evidence.ValidUntil <= clock.GetUtcNow()
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidAssessmentEvidence);
        }

        SchedulingRules.Id(evidence.StudentId);
        if (!Enum.IsDefined(evidence.Kind))
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidAssessmentEvidence);
        }

        if (!evidence.Allowed)
        {
            throw new UnprocessableEntityException(FailureReasons.AssessmentNotReady);
        }

        if (!evidence.LegalApplicabilityVerified)
        {
            throw new ServiceUnavailableException(FailureReasons.RuleVerificationRequired);
        }
        // Both assessment kinds reserve a single learner. Theory appointments are not a group lesson.
        var input = new CreateLessonCommand(
            request.SchoolId,
            request.BranchId,
            request.TeacherId,
            evidence.Category,
            request.StartsAt,
            request.EndsAt,
            request.EnrollmentId,
            evidence.StudentId,
            request.VehicleId
        );
        var snapshot = await schoolManagementClient.SchoolAsync(input, actor, ct);
        SchedulingRules.Snapshot(snapshot, input, actor, clock.GetUtcNow());
        if (!snapshot.TeacherAssessor)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        SchedulingRules.Interval(request.StartsAt, request.EndsAt);
        if (evidence.Kind == LessonKind.Practical)
        {
            SchedulingRules.Shape(input, LessonKind.Practical);
            var vehicle = await vehicleManagementClient.VehicleAsync(input, ct);
            if (
                !vehicle.Eligible
                || !vehicle.GateSupported
                || vehicle.VehicleId != request.VehicleId
                || vehicle.SchoolId != request.SchoolId
                || vehicle.TeacherId != request.TeacherId
                || vehicle.BranchId != request.BranchId
                || vehicle.Category != evidence.Category
                || vehicle.Revision < 1
                || vehicle.ValidUntil <= clock.GetUtcNow()
            )
            {
                throw new ServiceUnavailableException(FailureReasons.VehicleGateRequired);
            }
        }
        else if (request.VehicleId is not null)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        return await operationService.RunAsync(
            request.SchoolId,
            operation,
            OperationActions.CreateAssessment,
            null,
            request,
            actor,
            access,
            async (transaction, now) =>
            {
                await accessService.RequireNoBarrierAsync(snapshot, ct);
                if (evidence.ValidUntil <= clock.GetUtcNow())
                {
                    throw new ServiceUnavailableException(FailureReasons.AssessmentEvidenceExpired);
                }

                var row = new AssessmentAppointment
                {
                    Id = Guid.NewGuid(),
                    SchoolId = request.SchoolId,
                    Kind = evidence.Kind,
                    EnrollmentId = request.EnrollmentId,
                    StudentId = evidence.StudentId,
                    AssessmentDefinitionId = request.AssessmentDefinitionVersionId,
                    ReadinessEvaluationId = request.ReadinessEvaluationId,
                    Reason = request.Reason,
                    TeacherId = request.TeacherId,
                    VehicleId = request.VehicleId,
                    BranchId = request.BranchId,
                    CategoryCode = evidence.Category,
                    StartsAt = request.StartsAt,
                    EndsAt = request.EndsAt,
                    Status = LessonStatus.Scheduled,
                    CreatedAt = now,
                };
                // The rule evaluator represents individual theory assessment as a synthetic one-person group solely for counting.
                var session = new Session(
                    row.Id,
                    row.SchoolId,
                    row.Kind.ToString(),
                    row.TeacherId,
                    row.BranchId,
                    row.VehicleId,
                    row.Kind == LessonKind.Practical ? row.StudentId : null,
                    row.Kind == LessonKind.Theory ? row.Id : null,
                    [row.StudentId],
                    row.CategoryCode,
                    row.StartsAt,
                    row.EndsAt,
                    true,
                    true,
                    true
                );
                await placementService.EvaluateAsync(row.SchoolId, [session], [], operation, ct);
                assessmentAppointmentRepository.Add(row);
                foreach (
                    var resource in new[]
                    {
                        (ResourceKinds.Student, row.StudentId),
                        (ResourceKinds.Instructor, row.TeacherId),
                    }.Concat(row.VehicleId is Guid v ? [(ResourceKinds.Vehicle, v)] : [])
                )
                {
                    reservationClaimRepository.Add(
                        new ReservationClaim
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = row.SchoolId,
                            OperationId = operation,
                            AssessmentAppointmentId = row.Id,
                            ResourceKind = resource.Item1,
                            ResourceKey = resource.Item2,
                            StartsAt = row.StartsAt,
                            EndsAt = row.EndsAt,
                            Status = ReservationStatus.Active,
                            CreatedAt = now,
                        }
                    );
                }

                return AssessmentAppointmentMappings.ToDto(row);
            },
            ct
        );
    }

    public async Task<AssessmentAppointmentDetailDto[]> ListAsync(
        Guid school,
        Guid enrollment,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        SchedulingRules.Id(enrollment);
        await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var rows = await assessmentAppointmentRepository.ListOfEnrollmentAsync(school, enrollment, ct);
        return rows.OrderByDescending(x => x.StartsAt)
            .Select(x => new AssessmentAppointmentDetailDto(
                x.Id,
                x.SchoolId,
                x.EnrollmentId,
                x.AssessmentDefinitionId,
                x.ReadinessEvaluationId,
                x.TeacherId,
                x.Status,
                x.Revision,
                x.StartsAt,
                x.EndsAt
            ))
            .ToArray();
    }

    public async Task<AssessmentAppointmentDto> GetAsync(
        Guid school,
        Guid id,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return AssessmentAppointmentMappings.ToDto(
            await assessmentAppointmentRepository.FindAsync(school, id, ct)
                ?? throw new NotFoundException(FailureReasons.NotFound)
        );
    }

    public async Task<AssessmentAppointmentDto> CancelAsync(
        Guid school,
        Guid id,
        CancelLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<AssessmentAppointmentDto>(
            school,
            operation,
            OperationActions.CancelAssessment,
            id,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        SchedulingRules.Revision(request.ExpectedVersion);
        SchedulingRules.Reason(request.Reason);
        return await operationService.RunAsync(
            school,
            operation,
            OperationActions.CancelAssessment,
            id,
            request,
            actor,
            access,
            async (transaction, now) =>
            {
                var row = await assessmentAppointmentRepository.FindAsync(school, id, ct)
                    ?? throw new NotFoundException(FailureReasons.NotFound);
                if (row.Revision != request.ExpectedVersion || row.Status != LessonStatus.Scheduled)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                row.Revision++;
                row.Status = LessonStatus.Cancelled;
                foreach (var claim in await reservationClaimRepository.ListActiveOfAppointmentAsync(id, ct))
                {
                    claim.Status = ReservationStatus.Released;
                    claim.ReleasedAt = SchedulingRules.NotBefore(now, claim.CreatedAt);
                }
                return AssessmentAppointmentMappings.ToDto(row);
            },
            ct
        );
    }
}
