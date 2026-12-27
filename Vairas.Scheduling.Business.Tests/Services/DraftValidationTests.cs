namespace Vairas.Scheduling.Business.Tests.Services;

/// <summary>
/// AC-009, AC-010, AC-084: a draft never keeps a resource of another school, and a draft with a wrong time window is
/// saved with the problem named instead of being refused; such a draft cannot be submitted.
/// </summary>
[TestFixture, Category("Unit")]
public sealed class DraftValidationTests
{
    [TestCase("enrollment")]
    [TestCase("group")]
    [TestCase("teacher")]
    [TestCase("vehicle")]
    public void A_draft_that_names_a_foreign_resource_is_denied_and_nothing_is_stored(string kind)
    {
        var w = new TestWorld();
        var foreign = Guid.NewGuid();
        w.ForeignReferences.Add(foreign);
        var inputs = kind switch
        {
            "enrollment" => w.Inputs with { EnrollmentIds = [foreign] },
            "group" => w.Inputs with { GroupIds = [foreign] },
            "teacher" => w.Inputs with { TeacherIds = [foreign] },
            _ => w.Inputs with { VehicleIds = [foreign] },
        };
        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Requests.DraftAsync(null, inputs, Guid.NewGuid(), w.Actor, default)
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("ACCESS_DENIED"));
        Assert.That(w.Store.Rows.OfType<SchedulingRequest>(), Is.Empty);
    }

    [Test]
    public async Task A_draft_with_a_wrong_time_window_is_saved_with_the_problem_named_and_cannot_be_submitted()
    {
        var w = new TestWorld();
        var start = DateTimeOffset.Parse("2030-01-08T10:00:00Z");
        var draft = await w.Services.Requests.DraftAsync(
            null,
            w.Inputs with
            {
                Windows = [new(start, start.AddHours(-1))],
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(draft.Status, Is.EqualTo(RequestStatus.Draft));
        Assert.That(draft.MissingItems, Does.Contain("InvalidTimeWindow"));
        Assert.That(
            w.Store.Rows.OfType<SchedulingRequestWindow>(),
            Is.Empty,
            "an invalid interval is kept only in the draft inputs"
        );
        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Requests.SubmitAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("DRAFT_INCOMPLETE"));
        var fixedDraft = await w.Services.Requests.DraftAsync(
            draft.RequestId,
            w.Inputs with
            {
                ExpectedRevision = 1,
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(fixedDraft.MissingItems, Is.Empty);
    }

    [Test]
    public async Task A_request_made_stale_is_told_apart_from_an_unsubmitted_one()
    {
        var w = new TestWorld();
        var s = w.Services;
        var d = await s.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        Assert.That(
            BusinessAssert
                .ThrowsBusinessAsync(async () =>
                    await s.Requests.GenerateAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
                )!
                .Reason.Code,
            Is.EqualTo("REQUEST_NOT_SUBMITTED")
        );
        await s.Requests.SubmitAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        w.Store.Rows.OfType<SchedulingRequest>().Single().Status = RequestStatus.Stale;
        Assert.That(
            BusinessAssert
                .ThrowsBusinessAsync(async () =>
                    await s.Requests.GenerateAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
                )!
                .Reason.Code,
            Is.EqualTo("REQUEST_STALE")
        );
        Assert.That(
            BusinessAssert
                .ThrowsBusinessAsync(async () =>
                    await s.Requests.ConfirmAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
                )!
                .Reason.Code,
            Is.EqualTo("REQUEST_STALE")
        );
    }

    [Test]
    public async Task A_draft_with_a_reversed_period_is_saved_with_the_problem_named()
    {
        var w = new TestWorld();
        var draft = await w.Services.Requests.DraftAsync(
            null,
            w.Inputs with
            {
                PlanningStart = new(2030, 1, 9),
                PlanningEnd = new(2030, 1, 7),
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(draft.MissingItems, Does.Contain("PlanningPeriod"));
        var row = w.Store.Rows.OfType<SchedulingRequest>().Single();
        Assert.That(
            (row.PlanningStart, row.PlanningEnd),
            Is.EqualTo(((DateOnly?)null, (DateOnly?)null)),
            "the constrained columns hold only a valid period"
        );
    }

    [Test]
    public void A_draft_that_names_an_unknown_rule_version_is_denied()
    {
        var w = new TestWorld();
        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Requests.DraftAsync(
                null,
                w.Inputs with
                {
                    RuleVersionIds = [Guid.NewGuid()],
                },
                Guid.NewGuid(),
                w.Actor,
                default
            )
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("ACCESS_DENIED"));
        Assert.That(w.Store.Rows.OfType<SchedulingRequest>(), Is.Empty);
    }

    [Test]
    public async Task A_complete_draft_is_saved_with_the_problem_the_owner_names_and_a_corrected_one_loses_it()
    {
        // AC-007 / AC-009: a category that does not match the programme is named when the draft is saved, not at submission.
        var w = new TestWorld();
        w.PlanRefusal = new UnprocessableEntityException(FailureReasons.ReportedByOwner("CATEGORY_MISMATCH"));
        var saved = await w.Services.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        Assert.That(saved.Status, Is.EqualTo(RequestStatus.Draft));
        Assert.That(saved.MissingItems, Is.EqualTo(new[] { "Planning:CATEGORY_MISMATCH" }));
        Assert.That(
            (await w.Services.Requests.GetAsync(w.School, saved.RequestId, w.Actor, default)).MissingItems,
            Does.Contain("Planning:CATEGORY_MISMATCH")
        );
        w.PlanRefusal = null;
        var corrected = await w.Services.Requests.DraftAsync(
            saved.RequestId,
            w.Inputs with
            {
                ExpectedRevision = saved.Revision,
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(corrected.MissingItems, Is.Empty);
        // A problem named at save time is advice: once the owner accepts the plan, the same draft can be submitted, and the
        // submitted request no longer shows it.
        w.PlanRefusal = new UnprocessableEntityException(FailureReasons.ReportedByOwner("CATEGORY_MISMATCH"));
        var again = await w.Services.Requests.DraftAsync(
            saved.RequestId,
            w.Inputs with
            {
                ExpectedRevision = corrected.Revision,
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(again.MissingItems, Is.Not.Empty);
        w.PlanRefusal = null;
        var submitted = await w.Services.Requests.SubmitAsync(
            w.School,
            saved.RequestId,
            new(again.Revision),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That((submitted.Status, submitted.MissingItems.Count), Is.EqualTo((RequestStatus.Submitted, 0)));
    }

    [Test]
    public async Task An_ineligible_vehicle_is_named_when_the_draft_is_saved()
    {
        // AC-009: the vehicle the submission would refuse is a named, non-sensitive problem of the saved draft.
        var w = new TestWorld();
        w.VehicleEligible = false;
        var saved = await w.Services.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        Assert.That(saved.Status, Is.EqualTo(RequestStatus.Draft));
        Assert.That(saved.MissingItems, Is.EqualTo(new[] { "Planning:VEHICLE_NOT_ELIGIBLE" }));
        w.VehicleEligible = true;
        var corrected = await w.Services.Requests.DraftAsync(
            saved.RequestId,
            w.Inputs with
            {
                ExpectedRevision = saved.Revision,
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(corrected.MissingItems, Is.Empty);
    }

    [Test]
    public async Task Own_but_currently_ineligible_inputs_are_saved_as_named_problems_and_refused_at_submission()
    {
        // AC-009 / AC-084: an instructor whose membership ended, a planning period beyond the limit and an enrollment the
        // owner cannot plan are problems of the draft: it is saved, versioned and unsubmitted, and the submission refuses it.
        var w = new TestWorld();
        w.EndedTeachers.Add(w.Teacher);
        var ended = await w.Services.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        Assert.That(
            (ended.Status, ended.MissingItems.Single()),
            Is.EqualTo((RequestStatus.Draft, "Planning:TEACHER_NOT_CURRENT"))
        );
        w.EndedTeachers.Clear();
        var longPeriod = await w.Services.Requests.DraftAsync(
            null,
            w.Inputs with
            {
                PlanningEnd = new DateOnly(2030, 6, 1),
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(longPeriod.MissingItems, Is.EqualTo(new[] { "Planning:PLANNING_HORIZON_EXCEEDED" }));
        var refused = BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Requests.SubmitAsync(
                w.School,
                longPeriod.RequestId,
                new(longPeriod.Revision),
                Guid.NewGuid(),
                w.Actor,
                default
            )
        );
        Assert.That(refused.Reason.Code, Is.EqualTo("PLANNING_HORIZON_EXCEEDED"));
        w.PlanRefusal = new ForbiddenException(FailureReasons.AccessDenied);
        var notEligible = await w.Services.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        Assert.That(notEligible.MissingItems, Is.EqualTo(new[] { "Planning:ENROLLMENT_NOT_ELIGIBLE" }));
        Assert.That(w.Store.Rows.OfType<Lesson>(), Is.Empty);
    }

    [Test]
    public async Task Problems_named_by_different_owners_are_kept_together()
    {
        // R.33: the draft lists every problem at once, not only the first one found.
        var w = new TestWorld();
        w.EndedTeachers.Add(w.Teacher);
        w.VehicleEligible = false;
        var saved = await w.Services.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        Assert.That(
            saved.MissingItems,
            Is.EquivalentTo(new[] { "Planning:TEACHER_NOT_CURRENT", "Planning:VEHICLE_NOT_ELIGIBLE" })
        );
    }

    [Test]
    public async Task A_caller_cannot_plant_or_hide_problems_of_a_draft()
    {
        var w = new TestWorld();
        var saved = await w.Services.Requests.DraftAsync(
            null,
            w.Inputs with
            {
                Issues = ["Planning:INVENTED"],
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(saved.MissingItems, Is.Empty);
    }
}

/// <summary>US-005: an infeasible outcome is explained in categories that disclose nothing about other people or schools.</summary>
[TestFixture, Category("Unit")]
public sealed class InfeasibilityTests
{
    [Test]
    public async Task A_request_whose_only_time_is_already_taken_says_that_the_time_is_unavailable()
    {
        var w = new TestWorld();
        var s = w.Services;
        await s.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        w.PlanOverride = new LearningPlan(
            w.School,
            w.Programme,
            w.PlanVersion,
            true,
            [new(Guid.NewGuid(), LessonKind.Practical, 45, 1, [w.Practical()])]
        );
        var draft = await s.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        await s.Requests.SubmitAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        var proposal = await s.Requests.GenerateAsync(
            w.School,
            draft.RequestId,
            new(1),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(proposal.Status, Is.EqualTo(RequestStatus.Infeasible));
        Assert.That(proposal.Issues, Is.EqualTo(new[] { "HARD_CONSTRAINTS_UNSATISFIED", "TIME_OPTIONS_UNAVAILABLE" }));
        Assert.That(proposal.Lessons, Is.Empty);
        Assert.That(w.Store.Rows.OfType<CandidateLesson>(), Is.Empty);
        // A later read of the proposal gives the same reasons as the generation did.
        Assert.That(
            (await s.Requests.GetProposalAsync(w.School, draft.RequestId, 1, w.Actor, default)).Issues,
            Is.EqualTo(proposal.Issues)
        );
    }

    [Test]
    public async Task A_request_that_offers_fewer_times_than_lessons_says_so()
    {
        var w = new TestWorld();
        var s = w.Services;
        w.PlanOverride = new LearningPlan(
            w.School,
            w.Programme,
            w.PlanVersion,
            true,
            [new(Guid.NewGuid(), LessonKind.Practical, 45, 2, [w.Practical()])]
        );
        var draft = await s.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        await s.Requests.SubmitAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        var proposal = await s.Requests.GenerateAsync(
            w.School,
            draft.RequestId,
            new(1),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(proposal.Issues, Does.Contain("TOO_FEW_TIME_OPTIONS"));
    }
}

/// <summary>AC-090: availability is asked by school staff; staff permission is verified before anything is evaluated.</summary>
[TestFixture, Category("Unit")]
public sealed class AvailabilityPermissionTests
{
    [Test]
    public async Task A_caller_without_access_to_the_school_gets_no_availability_and_no_owner_is_asked()
    {
        var w = new TestWorld();
        var slot = DateTimeOffset.Parse("2030-01-07T08:00:00Z");
        Assert.That(
            (
                await w.Services.Availability.GetAsync(w.Practical(slot), slot, slot.AddMinutes(45), w.Actor, default)
            ).Slots,
            Is.Not.Null
        );
        w.Allowed = false;
        w.LastSchoolRequest = null;
        var denied = BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Availability.GetAsync(w.Practical(slot), slot, slot.AddMinutes(45), w.Actor, default)
        );
        Assert.That(denied.HttpStatus(), Is.EqualTo(403));
        Assert.That(w.LastSchoolRequest, Is.Null, "the learner, teacher and vehicle were not evaluated");
    }
}
