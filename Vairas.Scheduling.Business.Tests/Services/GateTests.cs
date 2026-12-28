namespace Vairas.Scheduling.Business.Tests.Services;

[TestFixture, Category("Unit")]
public sealed class GateTests
{
    [Test]
    public async Task Vehicle_block_and_exact_release_are_durable_and_payload_bound()
    {
        var w = new TestWorld();
        var request = new CreateVehicleBlockCommand(
            w.School,
            Guid.NewGuid(),
            w.Vehicle,
            "Maintenance",
            "RejectIfFutureBookings"
        );
        var blocked = await w.Services.Blocks.BlockAsync(request, "vehicle-management", default);
        Assert.That(blocked.Status, Is.EqualTo("Active"));
        Assert.That(
            await w.Services.Blocks.BlockAsync(request, "vehicle-management", default),
            Is.EqualTo(blocked with { Replayed = true })
        );
        Assert.That(
            await w.Services.Blocks.GetOutcomeAsync(w.School, request.OperationId, default),
            Is.EqualTo(blocked)
        );
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Blocks.BlockAsync(request with { Reason = "Deactivation" }, "vehicle-management", default)
        );
        var release = new ReleaseVehicleBlockCommand(w.School, request.OperationId, Guid.NewGuid(), "Reactivated");
        var done = await w.Services.Blocks.ReleaseAsync(blocked.BlockId!.Value, release, "vehicle-management", default);
        Assert.That(done.Status, Is.EqualTo("Released"));
        Assert.That(
            await w.Services.Blocks.ReleaseAsync(blocked.BlockId.Value, release, "vehicle-management", default),
            Is.EqualTo(done with { Replayed = true })
        );
    }

    [Test]
    public async Task Lesson_that_took_place_is_still_recorded_after_its_vehicle_is_blocked()
    {
        // The lesson ended, then the vehicle was deactivated before the teacher recorded the fact.
        var w = new TestWorld();
        var s = w.Services;
        var x = await s.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        var blocked = await w.Services.Blocks.BlockAsync(
            new(w.School, Guid.NewGuid(), w.Vehicle, "Deactivation", "RejectIfFutureBookings"),
            "vehicle-management",
            default
        );
        Assert.That(blocked.Status, Is.EqualTo("Active"));
        var completed = await s.Lessons.CompleteAsync(
            w.School,
            x.LessonId,
            new(1, x.StartsAt, x.EndsAt),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(completed.Status, Is.EqualTo(LessonStatus.Completed));
        var corrected = await s.Lessons.CorrectAsync(
            w.School,
            x.LessonId,
            new(2, x.StartsAt.AddMinutes(1), x.EndsAt.AddMinutes(1), "Verified evidence"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(corrected.Version, Is.EqualTo(3));
        // The block still refuses every new reservation of the vehicle.
        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Lessons.CreateAsync(
                w.Practical(DateTimeOffset.Parse("2030-01-14T08:00:00Z")),
                LessonKind.Practical,
                Guid.NewGuid(),
                w.Actor,
                default
            )
        );
        Assert.That(error.Reason.Code, Is.EqualTo("RESOURCE_UNAVAILABLE"));
    }

    [Test]
    public async Task Future_booking_rejects_block_under_stable_original_outcome()
    {
        var w = new TestWorld();
        await w.Services.Lessons.CreateAsync(
            w.Practical(w.Clock.Now.AddDays(1)),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var request = new CreateVehicleBlockCommand(
            w.School,
            Guid.NewGuid(),
            w.Vehicle,
            "Maintenance",
            "RejectIfFutureBookings"
        );
        var result = await w.Services.Blocks.BlockAsync(request, "vehicle-management", default);
        Assert.That(result.ErrorCode, Is.EqualTo("FUTURE_LESSONS_EXIST"));
        Assert.That(
            await w.Services.Blocks.BlockAsync(request, "vehicle-management", default),
            Is.EqualTo(result with { Replayed = true })
        );
        Assert.That(w.Store.Rows.OfType<VehicleBlock>(), Is.Empty);
    }

    [Test]
    public async Task Roster_update_never_rebinds_an_enrollment_to_another_person()
    {
        // AC-087: an enrollment's trusted person binding is never silently replaced or merged; a roster that names a different
        // person for an existing enrollment is refused and the booked participant and reservation stay as they were.
        var w = new TestWorld();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Theory(w.Clock.Now.AddDays(1)),
            LessonKind.Theory,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var impostor = new Participant(w.Enrollment, Guid.NewGuid());
        var op = Guid.NewGuid();
        var request = new PrepareSchoolTransitionCommand(
            w.School,
            op,
            w.Actor.UserId,
            1,
            2,
            "Group",
            w.Group,
            w.Clock.Now,
            false,
            null,
            null,
            [new(lesson.LessonId, 1, 2, [impostor])]
        );
        Assert.That((await w.Services.Transitions.PrepareAsync(request, default)).Status, Is.EqualTo("Prepared"));
        w.Decision = new(w.School, op, 1, 2, Wire.Hash(request), true, "LocalApplied");
        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Transitions.TransitionAsync(w.School, op, "commit", default)
        );
        Assert.That(error.Reason.Code, Is.EqualTo("IDENTITY_CHANGED"));
        Assert.That(error.HttpStatus(), Is.EqualTo(409));
        Assert.That(
            w.Store.Rows.OfType<LessonParticipant>().Single(x => x.EnrollmentId == w.Enrollment).StudentId,
            Is.EqualTo(w.Student)
        );
        Assert.That(w.Store.Rows.OfType<Lesson>().Single().Revision, Is.EqualTo(1));
    }

    [Test]
    public async Task Roster_addition_protects_both_bases_until_authoritative_School_commit()
    {
        var w = new TestWorld();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Theory(w.Clock.Now.AddDays(1)),
            LessonKind.Theory,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var replacement = new Participant(Guid.NewGuid(), Guid.NewGuid());
        var op = Guid.NewGuid();
        var request = new PrepareSchoolTransitionCommand(
            w.School,
            op,
            w.Actor.UserId,
            1,
            2,
            "Group",
            w.Group,
            w.Clock.Now,
            false,
            null,
            null,
            [new(lesson.LessonId, 1, 2, [replacement])]
        );
        Assert.That((await w.Services.Transitions.PrepareAsync(request, default)).Status, Is.EqualTo("Prepared"));
        Assert.That(
            (await w.Services.Transitions.GetOutcomeAsync(w.School, op, default)).Status,
            Is.EqualTo("Prepared")
        );
        Assert.That(
            w.Store.Rows.OfType<ReservationClaim>()
                .Count(x => x.ResourceKind == "Student" && x.Status == ReservationStatus.Active),
            Is.EqualTo(2)
        );
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Lessons.CreateAsync(
                w.Practical(w.Clock.Now.AddDays(2)),
                LessonKind.Practical,
                Guid.NewGuid(),
                w.Actor,
                default
            )
        );
        w.Decision = new(w.School, op, 1, 2, Wire.Hash(request), true, "LocalApplied");
        var completed = await w.Services.Transitions.TransitionAsync(w.School, op, "commit", default);
        Assert.That(completed.Status, Is.EqualTo("Committed"));
        Assert.That(
            (await w.Services.Transitions.TransitionAsync(w.School, op, "commit", default)).Status,
            Is.EqualTo("Committed")
        );
        Assert.That(
            w.Store.Rows.OfType<LessonParticipant>().Single(x => x.IsActive).StudentId,
            Is.EqualTo(replacement.StudentId)
        );
        Assert.That(w.Store.Rows.OfType<Lesson>().Single().Revision, Is.EqualTo(2));
        Assert.That(
            w.Store.Rows.OfType<ReservationClaim>()
                .Single(x => x.ResourceKind == "Student" && x.Status == ReservationStatus.Active)
                .ResourceKey,
            Is.EqualTo(replacement.StudentId)
        );
    }

    [Test]
    public async Task A_branch_with_a_future_assessment_appointment_cannot_be_closed_until_it_is_cancelled()
    {
        var w = new TestWorld();
        var slot = w.Practical(w.Clock.Now.AddDays(1));
        var appointment = await w.Services.Assessments.CreateAsync(
            new CreateAssessmentAppointmentCommand(
                w.School,
                w.Enrollment,
                Guid.NewGuid(),
                Guid.NewGuid(),
                w.Teacher,
                w.Branch,
                slot.StartsAt,
                slot.EndsAt,
                "Repeated assessment",
                w.Vehicle
            ),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        PrepareSchoolTransitionCommand Closing(Guid branch) =>
            new(w.School, Guid.NewGuid(), w.Actor.UserId, 1, 2, "Branch", branch, w.Clock.Now, true, null, null, []);

        var refusal = BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Transitions.PrepareAsync(Closing(w.Branch), default)
        );
        Assert.That(refusal.Reason.Code, Is.EqualTo("FUTURE_LESSONS_EXIST"));
        Assert.That(w.Store.Rows.OfType<SchoolTransition>(), Is.Empty);

        await w.Services.Assessments.CancelAsync(
            w.School,
            appointment.AppointmentId,
            new(1, "Branch closes"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(
            (await w.Services.Transitions.PrepareAsync(Closing(w.Branch), default)).Status,
            Is.EqualTo("Prepared")
        );
    }

    [Test]
    public async Task Unknown_School_outcome_never_releases_barrier_and_proved_abort_restores_floor()
    {
        var w = new TestWorld();
        var request = new PrepareSchoolTransitionCommand(
            w.School,
            Guid.NewGuid(),
            w.Actor.UserId,
            1,
            2,
            "Membership",
            Guid.NewGuid(),
            w.Clock.Now,
            false,
            null,
            null,
            []
        );
        await w.Services.Transitions.PrepareAsync(request, default);
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Transitions.TransitionAsync(w.School, request.OperationId, "abort", default)
        );
        Assert.That(w.Store.Rows.OfType<SchoolBarrier>().Single().PendingOperationId, Is.EqualTo(request.OperationId));
        w.Decision = new(w.School, request.OperationId, 1, 2, Wire.Hash(request), false, "Aborted");
        Assert.That(
            (await w.Services.Transitions.TransitionAsync(w.School, request.OperationId, "abort", default)).Status,
            Is.EqualTo("Aborted")
        );
        Assert.That(w.Store.Rows.OfType<SchoolBarrier>().Single().RevisionFloor, Is.EqualTo(1));
    }

    [Test]
    public async Task Proved_abort_before_delayed_prepare_creates_a_durable_tombstone()
    {
        var w = new TestWorld();
        var r = new PrepareSchoolTransitionCommand(
            w.School,
            Guid.NewGuid(),
            w.Actor.UserId,
            1,
            2,
            "Membership",
            Guid.NewGuid(),
            w.Clock.Now,
            false,
            null,
            null,
            []
        );
        w.Decision = new(w.School, r.OperationId, 1, 2, Wire.Hash(r), false, "Aborted");
        Assert.That(
            (await w.Services.Transitions.TransitionAsync(w.School, r.OperationId, "abort", default)).Status,
            Is.EqualTo("Aborted")
        );
        Assert.That((await w.Services.Transitions.PrepareAsync(r, default)).Status, Is.EqualTo("Aborted"));
        Assert.That(w.Store.Rows.OfType<SchoolBarrier>(), Is.Empty);
    }

    [Test]
    public async Task Future_allocations_block_eligibility_reduction()
    {
        var w = new TestWorld();
        await w.Services.Lessons.CreateAsync(
            w.Practical(w.Clock.Now.AddDays(1)),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(
            (await w.Services.Transitions.ListImpactsAsync(w.School, "School", w.School, w.Clock.Now, default)).Count,
            Is.EqualTo(1)
        );
        var transition = new PrepareSchoolTransitionCommand(
            w.School,
            Guid.NewGuid(),
            w.Actor.UserId,
            1,
            2,
            "School",
            w.School,
            w.Clock.Now,
            true,
            null,
            null,
            []
        );
        BusinessAssert.ThrowsBusinessAsync(async () => await w.Services.Transitions.PrepareAsync(transition, default));
        Assert.That(w.Store.Rows.OfType<SchoolBarrier>(), Is.Empty);
    }

    [Test]
    public async Task Missing_programme_and_changed_basis_cannot_become_feasible_proposal()
    {
        var w = new TestWorld();
        w.PlanComplete = false;
        var d = await w.Services.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Requests.SubmitAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
        );
        w.PlanComplete = true;
        await w.Services.Requests.SubmitAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        w.PlanVersion = "2";
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Requests.GenerateAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
        );
        w.PlanOverride = new(w.School, w.Programme, "1", true, []);
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Requests.SubmitAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
        );
    }

    [Test]
    public void Recurrence_is_bounded_and_rejects_DST_ambiguity()
    {
        var daily = new LessonRecurrence(
            RecurrenceFrequency.Daily,
            1,
            [],
            new(10, 0),
            new(2030, 1, 1),
            null,
            3,
            Guid.NewGuid()
        );
        Assert.That(RecurrenceExpander.Expand(daily, 90, 100).Count, Is.EqualTo(3));
        Assert.That(
            RecurrenceExpander
                .Expand(
                    daily with
                    {
                        Frequency = RecurrenceFrequency.Weekly,
                        Weekdays = [1, 3],
                        OccurrenceCount = 4,
                    },
                    90,
                    100
                )
                .Count,
            Is.EqualTo(4)
        );
        var ambiguous = daily with { StartsOn = new(2026, 10, 25), LocalStartTime = new(3, 30), OccurrenceCount = 1 };
        BusinessAssert.ThrowsBusiness(() => RecurrenceExpander.Expand(ambiguous, 90, 100));
        BusinessAssert.ThrowsBusiness(() => RecurrenceExpander.Expand(daily with { Interval = 0 }, 90, 100));
    }
}
