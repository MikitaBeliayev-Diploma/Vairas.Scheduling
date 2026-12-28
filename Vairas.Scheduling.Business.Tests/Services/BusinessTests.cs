namespace Vairas.Scheduling.Business.Tests.Services;

[TestFixture, Category("Unit")]
public sealed class BusinessTests
{
    [Test]
    public async Task Practical_lifecycle_retains_history_claims_outbox_and_exact_retry()
    {
        var w = new TestWorld();
        var service = w.Services;
        var operation = Guid.NewGuid();
        var lesson = await service.Lessons.CreateAsync(
            w.Practical(),
            LessonKind.Practical,
            operation,
            w.Actor,
            default
        );
        Assert.That(
            await service.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, operation, w.Actor, default),
            Is.EqualTo(lesson)
        );
        Assert.That(w.Store.Rows.OfType<Lesson>().Count(), Is.EqualTo(1));
        Assert.That(w.Store.Rows.OfType<ReservationClaim>().Count(), Is.EqualTo(3));
        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
            await service.Lessons.CreateAsync(
                w.Practical() with
                {
                    EndsAt = w.Practical().EndsAt.AddMinutes(45),
                },
                LessonKind.Practical,
                operation,
                w.Actor,
                default
            )
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("IDEMPOTENCY_KEY_REUSED"));
        var get = await service.Lessons.GetAsync(w.School, lesson.LessonId, w.Actor, default);
        Assert.That(get, Is.EqualTo(lesson));
        var moved = await service.Lessons.RescheduleAsync(
            w.School,
            lesson.LessonId,
            new(1, lesson.StartsAt.AddHours(2), lesson.EndsAt.AddHours(2), "Moved"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(moved.Version, Is.EqualTo(2));
        var canceled = await service.Lessons.CancelAsync(
            w.School,
            lesson.LessonId,
            new(2, "Cancelled"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(canceled.Status, Is.EqualTo(LessonStatus.Cancelled));
        Assert.That(w.Store.Rows.OfType<LessonChange>().Count(), Is.EqualTo(2));
        Assert.That(w.Store.Rows.OfType<ReservationClaim>().All(x => x.Status == ReservationStatus.Released), Is.True);
        Assert.That(
            w.Store.Rows.OfType<OutboxMessage>().Select(x => x.EventType),
            Is.EqualTo(new[] { "LessonScheduled", "LessonRescheduled", "LessonCancelled" })
        );
        Assert.That(
            (await service.Operations.GetAsync(w.School, operation, w.Actor, default)).Status,
            Is.EqualTo(OperationStatus.Committed)
        );
    }

    [Test]
    public async Task Rejected_reschedule_preserves_original_and_records_stable_rejection()
    {
        var w = new TestWorld();
        var s = w.Services;
        var first = await s.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        var second = await s.Lessons.CreateAsync(
            w.Practical(first.StartsAt.AddHours(2)),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var op = Guid.NewGuid();
        var change = new RescheduleLessonCommand(1, first.StartsAt, first.EndsAt, "conflict");
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Lessons.RescheduleAsync(w.School, second.LessonId, change, op, w.Actor, default)
        );
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Lessons.RescheduleAsync(w.School, second.LessonId, change, op, w.Actor, default)
        );
        Assert.That(
            (await s.Lessons.GetAsync(w.School, second.LessonId, w.Actor, default)).StartsAt,
            Is.EqualTo(second.StartsAt)
        );
        Assert.That(w.Store.Rows.OfType<LessonChange>(), Is.Empty);
        Assert.That(
            (await s.Operations.GetAsync(w.School, op, w.Actor, default)).Status,
            Is.EqualTo(OperationStatus.Rejected)
        );
    }

    [Test]
    public void School_rule_owner_cannot_override_or_relax_a_mandatory_legal_rule()
    {
        // US-025 / AC-070: school rules are limited to school-only codes and are evaluated in addition to the locked legal layer.
        var w = new TestWorld();
        var s = w.Services;
        var legal = w
            .Store.Rows.OfType<SchedulingRuleVersion>()
            .Where(x => x.SourceKind == "Legal")
            .Select(x => (x.Id, x.RuleCode, x.NumericLimit, x.OverridePolicy))
            .ToArray();
        Assert.That(legal, Is.Not.Empty);
        Assert.That(legal.All(x => x.OverridePolicy == "Locked"), Is.True);
        foreach (var code in legal.Select(x => x.RuleCode).Distinct())
        {
            var error = BusinessAssert.ThrowsBusinessAsync(async () =>
                await s.Rules.PublishAsync(
                    new(
                        w.School,
                        code,
                        100000,
                        0,
                        "Minutes",
                        "School",
                        DateTimeOffset.Parse("2029-01-01T00:00:00Z"),
                        "Attempt to relax a legal limit"
                    ),
                    Guid.NewGuid(),
                    w.Actor,
                    default
                )
            );
            Assert.That((error.HttpStatus(), error.Reason.Code), Is.EqualTo((400, "VALIDATION_FAILED")), code);
        }
        Assert.That(
            w.Store.Rows.OfType<SchedulingRuleVersion>()
                .Where(x => x.SourceKind == "Legal")
                .Select(x => (x.Id, x.RuleCode, x.NumericLimit, x.OverridePolicy)),
            Is.EqualTo(legal)
        );
        Assert.That(w.Store.Rows.OfType<SchedulingRuleVersion>().Count(x => x.SourceKind != "Legal"), Is.Zero);
    }

    [Test]
    public async Task Cancelled_lesson_cannot_be_completed_and_keeps_its_state()
    {
        // US-017 / AC-044: a lesson whose state does not permit completion is shown as is and the completion is refused.
        var w = new TestWorld();
        var s = w.Services;
        var x = await s.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        var cancelled = await s.Lessons.CancelAsync(
            w.School,
            x.LessonId,
            new(1, "Cancelled by the school"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        foreach (var version in new[] { 1, cancelled.Version })
        {
            var error = BusinessAssert.ThrowsBusinessAsync(async () =>
                await s.Lessons.CompleteAsync(
                    w.School,
                    x.LessonId,
                    new(version, x.StartsAt, x.EndsAt),
                    Guid.NewGuid(),
                    w.Actor,
                    default
                )
            );
            Assert.That(error.HttpStatus(), Is.EqualTo(409));
        }
        Assert.That(
            (await s.Lessons.GetAsync(w.School, x.LessonId, w.Actor, default)).Status,
            Is.EqualTo(LessonStatus.Cancelled)
        );
        Assert.That(w.Store.Rows.OfType<OutboxMessage>().Any(m => m.EventType == "LessonCompleted"), Is.False);
    }

    [Test]
    public async Task Physical_completion_and_correction_emit_new_revisions_without_teaching_credit()
    {
        var w = new TestWorld();
        var s = w.Services;
        var x = await s.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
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
        var source = await s.Lessons.GetTrainingSourceAsync(w.School, x.LessonId, default);
        Assert.Multiple(() =>
        {
            Assert.That(source.SourceValid, Is.True);
            Assert.That(source.LessonRevision, Is.EqualTo(3));
            Assert.That(source.ActualStart, Is.EqualTo(corrected.ActualStart));
        });
        Assert.That(w.Store.Rows.OfType<OutboxMessage>().Count(x => x.EventType == "LessonCompleted"), Is.EqualTo(2));
        var before = w.Store.Rows.OfType<LessonChange>().Last();
        Assert.That(before.PreviousActualStart, Is.EqualTo(completed.ActualStart));
        var legacy = w.Store.Rows.OfType<Lesson>().Single();
        legacy.ActualStart = null;
        legacy.ActualEnd = null;
        Assert.That((await s.Lessons.GetTrainingSourceAsync(w.School, x.LessonId, default)).SourceValid, Is.False);
    }

    [Test]
    public async Task Theory_snapshot_changes_are_not_silently_applied_during_reschedule()
    {
        var w = new TestWorld();
        var s = w.Services;
        var x = await s.Lessons.CreateAsync(w.Theory(), LessonKind.Theory, Guid.NewGuid(), w.Actor, default);
        Assert.That(w.Store.Rows.OfType<LessonParticipant>().Count(), Is.EqualTo(1));
        w.MembershipRevision++;
        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Lessons.RescheduleAsync(
                w.School,
                x.LessonId,
                new(1, x.StartsAt.AddHours(2), x.EndsAt.AddHours(2), "move"),
                Guid.NewGuid(),
                w.Actor,
                default
            )
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("ROSTER_CHANGED"));
    }

    [Test]
    public async Task Draft_submission_generation_confirmation_is_atomic_and_immutable()
    {
        var w = new TestWorld();
        var s = w.Services;
        var draft = await s.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        Assert.That(
            (await s.Requests.GetAsync(w.School, draft.RequestId, w.Actor, default)).Status,
            Is.EqualTo(RequestStatus.Draft)
        );
        // AC-088: an unsubmitted draft is told apart from stale or infeasible outcomes and never yields a proposal or lessons.
        var unsubmitted = BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Requests.GenerateAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
        );
        Assert.That(unsubmitted.Reason.Code, Is.EqualTo("REQUEST_NOT_SUBMITTED"));
        Assert.That(unsubmitted.HttpStatus(), Is.EqualTo(409));
        Assert.That(
            BusinessAssert
                .ThrowsBusinessAsync(async () =>
                    await s.Requests.ConfirmAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
                )
                .Reason.Code,
            Is.EqualTo("REQUEST_NOT_SUBMITTED")
        );
        Assert.That(w.Store.Rows.OfType<CandidateLesson>(), Is.Empty);
        Assert.That(w.Store.Rows.OfType<Lesson>(), Is.Empty);
        var submitted = await s.Requests.SubmitAsync(
            w.School,
            draft.RequestId,
            new(1),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(submitted.Status, Is.EqualTo(RequestStatus.Submitted));
        var proposal = await s.Requests.GenerateAsync(
            w.School,
            draft.RequestId,
            new(1),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.Multiple(() =>
        {
            Assert.That(proposal.Status, Is.EqualTo(RequestStatus.Ready));
            Assert.That(w.Store.Rows.OfType<Lesson>(), Is.Empty);
        });
        var page = await s.Requests.ListAsync(w.School, 0, 20, w.Actor, default);
        Assert.That(page.Items.Single().Request.RequestId, Is.EqualTo(draft.RequestId));
        Assert.That(page.Items.Single().HasProposal, Is.True);
        var retained = await s.Requests.GetProposalAsync(w.School, draft.RequestId, 1, w.Actor, default);
        Assert.That(retained.Lessons, Has.Count.EqualTo(proposal.Lessons.Count));
        Assert.That(retained.TheoryLessons, Has.Count.EqualTo(proposal.TheoryLessons.Count));
        Assert.That(w.Store.Rows.OfType<Lesson>(), Is.Empty, "Reading a proposal must not reserve lessons.");
        var result = await s.Requests.ConfirmAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        Assert.That(result.LessonIds.Count, Is.EqualTo(2));
        Assert.That(
            (await s.Requests.GetAsync(w.School, draft.RequestId, w.Actor, default)).Status,
            Is.EqualTo(RequestStatus.Confirmed)
        );
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Requests.DraftAsync(
                draft.RequestId,
                w.Inputs with
                {
                    ExpectedRevision = 1,
                },
                Guid.NewGuid(),
                w.Actor,
                default
            )
        );
    }

    [Test]
    public async Task Draft_revision_supersedes_frozen_source_and_rejects_stale_confirmation()
    {
        var w = new TestWorld();
        var s = w.Services;
        var d = await s.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        await s.Requests.SubmitAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        await s.Requests.GenerateAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        var revised = await s.Requests.DraftAsync(
            d.RequestId,
            w.Inputs with
            {
                ExpectedRevision = 1,
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(revised.Revision, Is.EqualTo(2));
        Assert.That(
            w.Store.Rows.OfType<SchedulingRequest>().Single(x => x.Revision == 1).Status,
            Is.EqualTo(RequestStatus.Stale)
        );
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Requests.ConfirmAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
        );
    }

    [Test]
    public async Task A_school_can_neither_publish_nor_revise_a_mandatory_legal_rule()
    {
        // AC-070: apart from the legal code or rule it names, each command is one the school may publish.
        var w = new TestWorld();
        var s = w.Services;
        var allowed = new PublishSchedulingRuleCommand(
            w.School,
            RuleCodes.SchoolMaxPracticalLessonsPerWeek,
            2,
            0,
            "Lessons",
            "School",
            w.Clock.Now,
            "Synthetic policy",
            Reason: "School decision"
        );
        var legal = w.Store.Rows.OfType<SchedulingRuleVersion>().ToArray();
        Assert.That(legal.Select(x => x.RuleCode), Is.EquivalentTo(RuleCodes.MandatoryLegal));
        foreach (var rule in legal)
        {
            var published = BusinessAssert.ThrowsBusinessAsync(async () =>
                await s.Rules.PublishAsync(allowed with { RuleType = rule.RuleCode }, Guid.NewGuid(), w.Actor, default)
            );
            Assert.That(
                (published.HttpStatus(), published.Reason.Code),
                Is.EqualTo((400, "INVALID_SCHOOL_RULE")),
                rule.RuleCode
            );
            var revised = BusinessAssert.ThrowsBusinessAsync(async () =>
                await s.Rules.PublishAsync(
                    allowed with
                    {
                        RuleId = rule.RuleId,
                        ExpectedRevision = rule.Revision,
                    },
                    Guid.NewGuid(),
                    w.Actor,
                    default
                )
            );
            Assert.That((revised.HttpStatus(), revised.Reason.Code), Is.EqualTo((404, "NOT_FOUND")), rule.RuleCode);
        }

        Assert.That(
            w.Store.Rows.OfType<SchedulingRuleVersion>()
                .Select(x => (x.Id, x.RuleCode, x.Revision, x.NumericLimit, x.SourceKind, x.EffectiveTo)),
            Is.EqualTo(legal.Select(x => (x.Id, x.RuleCode, x.Revision, x.NumericLimit, x.SourceKind, x.EffectiveTo)))
        );
        await s.Rules.PublishAsync(allowed, Guid.NewGuid(), w.Actor, default);
        Assert.That(w.Store.Rows.OfType<SchedulingRuleVersion>().Count(), Is.EqualTo(legal.Length + 1));
    }

    [Test]
    public async Task Rule_publication_is_versioned_and_requires_explicit_permission()
    {
        var w = new TestWorld();
        var s = w.Services;
        var request = new PublishSchedulingRuleCommand(
            w.School,
            RuleCodes.SchoolMaxPracticalLessonsPerWeek,
            2,
            0,
            "Lessons",
            "School",
            w.Clock.Now,
            "Synthetic policy",
            Reason: "School decision"
        );
        var one = await s.Rules.PublishAsync(request, Guid.NewGuid(), w.Actor, default);
        var two = await s.Rules.PublishAsync(
            request with
            {
                RuleId = one.RuleId,
                ExpectedRevision = 1,
                Value = 3,
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(two.Revision, Is.EqualTo(2));
        w.RuleOwner = false;
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Rules.PublishAsync(request, Guid.NewGuid(), w.Actor, default)
        );
    }

    [Test]
    public async Task Rule_history_lists_superseded_versions_and_effective_only_returns_the_revision_in_force()
    {
        var w = new TestWorld();
        var s = w.Services;
        var request = new PublishSchedulingRuleCommand(
            w.School,
            RuleCodes.SchoolMaxPracticalLessonsPerWeek,
            2,
            0,
            "Lessons",
            "School",
            w.Clock.Now.AddDays(-1),
            "Synthetic policy",
            Reason: "School decision"
        );
        var one = await s.Rules.PublishAsync(request, Guid.NewGuid(), w.Actor, default);
        var two = await s.Rules.PublishAsync(
            request with
            {
                RuleId = one.RuleId,
                ExpectedRevision = 1,
                Value = 3,
            },
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var all = await s.Rules.ListVersionsAsync(w.School, one.RuleId, false, 100, w.Actor, default);
        var effective = await s.Rules.ListVersionsAsync(w.School, null, true, 100, w.Actor, default);
        Assert.That(all.Select(x => x.Revision), Is.EquivalentTo(new[] { 1, 2 }));
        Assert.That(all.Single(x => x.Revision == 1).Superseded, Is.True);
        Assert.That(
            effective.Where(x => x.RuleId == one.RuleId).Select(x => x.RuleVersionId),
            Is.EqualTo(new[] { two.RuleVersionId })
        );
        Assert.That(effective.Single(x => x.RuleVersionId == two.RuleVersionId).Value, Is.EqualTo(3m));
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Rules.ListVersionsAsync(w.School, null, false, 0, w.Actor, default)
        );
    }

    [Test]
    public async Task Assessment_allocation_and_cancellation_do_not_mutate_readiness()
    {
        var w = new TestWorld();
        var s = w.Services;
        var input = new CreateAssessmentAppointmentCommand(
            w.School,
            w.Enrollment,
            Guid.NewGuid(),
            Guid.NewGuid(),
            w.Teacher,
            w.Branch,
            w.Practical().StartsAt,
            w.Practical().EndsAt,
            "Repeated assessment",
            w.Vehicle
        );
        var result = await s.Assessments.CreateAsync(input, Guid.NewGuid(), w.Actor, default);
        Assert.That(
            (await s.Assessments.GetAsync(w.School, result.AppointmentId, w.Actor, default)).Status,
            Is.EqualTo(LessonStatus.Scheduled)
        );
        var appointments = await s.Assessments.ListAsync(w.School, input.EnrollmentId, w.Actor, default);
        Assert.That(appointments.Select(x => x.AppointmentId), Does.Contain(result.AppointmentId));
        Assert.That(
            appointments.Single(x => x.AppointmentId == result.AppointmentId).AssessmentDefinitionVersionId,
            Is.EqualTo(input.AssessmentDefinitionVersionId)
        );
        Assert.That(await s.Assessments.ListAsync(w.School, Guid.NewGuid(), w.Actor, default), Is.Empty);
        var cancelled = await s.Assessments.CancelAsync(
            w.School,
            result.AppointmentId,
            new(1, "cancel"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(cancelled.Version, Is.EqualTo(2));
        w.AssessmentAllowed = false;
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Assessments.CreateAsync(input, Guid.NewGuid(), w.Actor, default)
        );
    }

    [Test]
    public async Task Personal_calendar_and_provisional_availability_do_not_reserve()
    {
        var w = new TestWorld();
        var s = w.Services;
        var input = w.Practical();
        await s.Lessons.CreateAsync(input, LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        Assert.That(
            (
                await s.Lessons.ListMineAsync(
                    w.School,
                    input.StartsAt.AddHours(-1),
                    input.EndsAt.AddHours(1),
                    w.Actor,
                    default
                )
            ).Count,
            Is.EqualTo(1)
        );
        var available = await s.Availability.GetAsync(
            input,
            input.StartsAt,
            input.EndsAt.AddMinutes(45),
            w.Actor,
            default
        );
        Assert.That(available.Slots.Count, Is.EqualTo(1));
        Assert.That(w.Store.Rows.OfType<Lesson>().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Administrator_lists_every_lesson_of_the_school_and_nobody_else_can()
    {
        var w = new TestWorld();
        var s = w.Services;
        var first = w.Practical();
        var second = w.Theory(first.StartsAt.AddDays(1));
        await s.Lessons.CreateAsync(first, LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        await s.Lessons.CreateAsync(second, LessonKind.Theory, Guid.NewGuid(), w.Actor, default);
        // The administrator is neither the teacher nor a learner of these lessons.
        w.Actor = w.Actor with { TeacherId = null, StudentId = null };
        var from = first.StartsAt.AddHours(-1);
        var to = second.EndsAt.AddHours(1);
        Assert.That(await s.Lessons.ListMineAsync(w.School, from, to, w.Actor, default), Is.Empty);
        var all = await s.Lessons.ListOfSchoolAsync(w.School, from, to, w.Actor, default);
        Assert.That(all.Select(x => x.StartsAt), Is.EqualTo(new[] { first.StartsAt, second.StartsAt }));
        Assert.That(
            (await s.Lessons.ListOfSchoolAsync(w.School, from, first.EndsAt, w.Actor, default)).Count,
            Is.EqualTo(1)
        );
        Assert.That(await s.Lessons.ListOfSchoolAsync(Guid.NewGuid(), from, to, w.Actor, default), Is.Empty);
        Assert.ThrowsAsync<BadRequestException>(async () =>
            await s.Lessons.ListOfSchoolAsync(w.School, from, from.AddDays(32), w.Actor, default)
        );
        w.Admin = false;
        Assert.ThrowsAsync<ForbiddenException>(async () =>
            await s.Lessons.ListOfSchoolAsync(w.School, from, to, w.Actor, default)
        );
    }

    [Test]
    public async Task Events_carry_the_correlation_id_of_the_request_that_caused_them()
    {
        var w = new TestWorld();
        var s = w.Services;
        using (CorrelationScope.Begin("corr-2030-01-07-001"))
        {
            await s.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        }

        Assert.That(CorrelationScope.Current, Is.Null);
        // Work that no request or message caused has no correlation to copy; the sender then falls back to the event ID.
        await s.Lessons.CreateAsync(
            w.Practical(DateTimeOffset.Parse("2030-01-08T08:00:00Z")),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var events = w.Store.Rows.OfType<OutboxMessage>().Where(x => x.EventType == "LessonScheduled").ToArray();
        Assert.That(events.Select(x => x.CorrelationId), Is.EquivalentTo(new[] { "corr-2030-01-07-001", null }));
        using (CorrelationScope.Begin(new string('x', 300)))
        {
            Assert.That(CorrelationScope.Current!.Length, Is.EqualTo(128));
        }
    }

    [Test]
    public void Cross_school_learner_conflict_check_always_runs_with_default_options()
    {
        // AC-018/AC-083/AC-099: no configuration switch exists; default options check the learner across all schools before committing.
        var w = new TestWorld();
        var service = w.Store.Create(w, w.Clock, new SchedulingOptions());
        Assert.DoesNotThrowAsync(async () =>
            await service.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default)
        );
        Assert.That(w.Reads, Is.GreaterThan(0), "The global availability lookup ran.");
        Assert.That(w.Store.Rows.OfType<Lesson>(), Has.Exactly(1).Items);
    }

    [
        TestCase("denied"),
        TestCase("vehicle"),
        TestCase("gate"),
        TestCase("expired"),
        TestCase("roster"),
        TestCase("barrier")
    ]
    public void Untrusted_or_missing_authority_cannot_reach_global_lookup(string mode)
    {
        var w = new TestWorld();
        var input = w.Practical();
        var kind = LessonKind.Practical;
        switch (mode)
        {
            case "denied":
                w.Allowed = false;
                break;
            case "vehicle":
                w.VehicleEligible = false;
                break;
            case "gate":
                w.VehicleGate = false;
                break;
            case "expired":
                w.Actor = w.Actor with { ValidUntil = w.Clock.Now };
                break;
            case "roster":
                w.Participants = [];
                input = w.Theory();
                kind = LessonKind.Theory;
                break;
            case "barrier":
                w.Store.Rows.Add(
                    new SchoolBarrier
                    {
                        SchoolId = w.School,
                        PendingOperationId = Guid.NewGuid(),
                        RevisionFloor = 2,
                    }
                );
                break;
        }
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Lessons.CreateAsync(input, kind, Guid.NewGuid(), w.Actor, default)
        );
        Assert.That(w.Reads, Is.Zero);
        Assert.That(w.Store.Rows.OfType<Lesson>(), Is.Empty);
    }

    [Test]
    public async Task Delegated_commands_require_exact_confirmation_and_share_core_rules()
    {
        var w = new TestWorld();
        w.Actor = w.Actor with { Channel = "MCP", Workload = "mcp-adapter", ConfirmationId = Guid.NewGuid() };
        var operation = Guid.NewGuid();
        var original = await w.Services.Lessons.CreateAsync(
            w.Practical(),
            LessonKind.Practical,
            operation,
            w.Actor,
            default
        );
        Assert.That(w.Confirms, Is.EqualTo(1));
        w.VehicleEligible = false;
        Assert.That(
            await w.Services.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, operation, w.Actor, default),
            Is.EqualTo(original)
        );
        Assert.That(w.Confirms, Is.EqualTo(1));
        w.Admin = false;
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, operation, w.Actor, default)
        );
        w.Admin = true;
        w.Actor = w.Actor with { ConfirmationId = null };
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await w.Services.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default)
        );
    }

    [Test]
    public void Fingerprint_binds_actor_channel_exact_payload_and_expected_revision()
    {
        var w = new TestWorld();
        var a = SchedulingRules.Fingerprint(
            "Action",
            w.School,
            w.Enrollment,
            new { value = "a", expectedRevision = 1 },
            w.Actor
        );
        Assert.That(
            SchedulingRules.Fingerprint(
                "Action",
                w.School,
                w.Enrollment,
                new { expectedRevision = 1, value = "a" },
                w.Actor
            ),
            Is.EqualTo(a)
        );
        Assert.That(
            SchedulingRules.Fingerprint(
                "Action",
                w.School,
                w.Enrollment,
                new { value = " a", expectedRevision = 1 },
                w.Actor
            ),
            Is.Not.EqualTo(a)
        );
        Assert.That(
            SchedulingRules.Fingerprint(
                "Action",
                w.School,
                w.Enrollment,
                new { value = "a", expectedRevision = 2 },
                w.Actor
            ),
            Is.Not.EqualTo(a)
        );
    }

    [Test]
    public async Task Typed_preferences_rank_feasible_options_and_search_limit_is_not_infeasibility()
    {
        var w = new TestWorld();
        var s = w.Services;
        await s.Lessons.CreateAsync(
            w.Practical(w.Practical().StartsAt.AddHours(2)),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        await s.Rules.PublishAsync(
            new(
                w.School,
                RuleCodes.SchoolMaxLessonsPerDay,
                1,
                0,
                "Lessons",
                "School",
                DateTimeOffset.Parse("2029-01-01T00:00:00Z"),
                "Synthetic preference",
                Severity: "Preference",
                Reason: "Prefer separate dates"
            ),
            Guid.NewGuid(),
            w.Actor,
            default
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
        Assert.That(proposal.Lessons.Single().StartsAt.Day, Is.EqualTo(8));
        Assert.That(proposal.Issues, Is.Empty);
        Assert.That(
            proposal.UnmetPreferences,
            Is.Empty,
            "A satisfied preference is reported separately from hard issues."
        );
        var rejected = SchedulingRules.Session(
            new Lesson
            {
                Id = Guid.NewGuid(),
                SchoolId = w.School,
                Kind = LessonKind.Practical,
                TeacherId = w.Teacher,
                BranchId = w.Branch,
                StudentId = w.Student,
                VehicleId = w.Vehicle,
                CategoryCode = "B",
                StartsAt = w.Practical().StartsAt,
                EndsAt = w.Practical().EndsAt,
            },
            [w.Student]
        );
        var booked = SchedulingRules.Session(w.Store.Rows.OfType<Lesson>().Single(), [w.Student]);
        Assert.That(
            ScheduleGenerator.UnmetPreferences(
                [0],
                [rejected],
                [booked],
                w.Store.Rows.OfType<SchedulingRuleVersion>().Select(SchedulingRules.Rule).ToArray(),
                w.School
            ),
            Is.EqualTo(new[] { RuleCodes.SchoolMaxLessonsPerDay }),
            "A same-day placement stays possible but is labelled as an unmet preference."
        );
        var input = w.Practical();
        var session = SchedulingRules.Session(
            new Lesson
            {
                Id = Guid.NewGuid(),
                SchoolId = w.School,
                Kind = LessonKind.Practical,
                TeacherId = w.Teacher,
                BranchId = w.Branch,
                StudentId = w.Student,
                VehicleId = w.Vehicle,
                CategoryCode = "B",
                StartsAt = input.StartsAt,
                EndsAt = input.EndsAt,
            },
            [w.Student]
        );
        var plan = new LearningPlan(
            w.School,
            w.Programme,
            "1",
            true,
            [new(Guid.NewGuid(), LessonKind.Practical, 45, 1, [input])]
        );
        var error = BusinessAssert.ThrowsBusiness(() =>
            ScheduleGenerator.Generate(
                plan,
                [session],
                [],
                w.Store.Rows.OfType<SchedulingRuleVersion>().Select(SchedulingRules.Rule).ToArray(),
                w.School,
                [],
                new() { MaximumSearchNodes = 1 },
                default
            )
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("GENERATION_LIMIT_REACHED"));
    }
}
