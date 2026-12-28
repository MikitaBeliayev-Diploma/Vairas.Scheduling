namespace Vairas.Scheduling.Tests.Database;

[TestFixture, Category("Integration"), NonParallelizable]
public sealed class PostgresTests
{
    private PostgresFixture pg = null!;

    [OneTimeSetUp]
    public async Task Start()
    {
        pg = new();
        await pg.Start();
    }

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (pg is not null)
        {
            await pg.DisposeAsync();
        }
    }

    [Test]
    public async Task Stored_theory_assessment_appointments_keep_their_session_shape_for_later_bookings()
    {
        // Regression: the reservation authority read theory appointments back without their synthetic group, which the
        // rule engine rejects as INVALID_SESSION, so every later booking in the same accounting window failed.
        var w = new TestWorld();
        var s = pg.Services(w);
        var first = DateTimeOffset.Parse("2030-03-12T08:00:00Z");
        CreateAssessmentAppointmentCommand Theory(DateTimeOffset at) =>
            new(
                w.School,
                w.Enrollment,
                Guid.NewGuid(),
                Guid.NewGuid(),
                w.Teacher,
                w.Branch,
                at,
                at.AddMinutes(45),
                "Repeated assessment"
            );
        var stored = await s.Assessments.CreateAsync(Theory(first), Guid.NewGuid(), w.Actor, default);
        var read = (
            await pg.Reader.ReadAsync(w.School, [w.Student], first.AddDays(-1), first.AddDays(1), default)
        ).Single(x => x.Id == stored.AppointmentId);
        Assert.That(
            (read.Kind, read.GroupId, read.StudentId, read.StudentIds.Single()),
            Is.EqualTo(("Theory", (Guid?)stored.AppointmentId, (Guid?)null, w.Student))
        );
        Assert.That(
            (await s.Assessments.CreateAsync(Theory(first.AddDays(1)), Guid.NewGuid(), w.Actor, default)).Status,
            Is.EqualTo(LessonStatus.Scheduled)
        );
        Assert.That(
            (
                await s.Lessons.CreateAsync(
                    w.Practical(first.AddDays(2)),
                    LessonKind.Practical,
                    Guid.NewGuid(),
                    w.Actor,
                    default
                )
            ).Status,
            Is.EqualTo(LessonStatus.Scheduled)
        );
    }

    [Test]
    public async Task Busy_writer_lock_refuses_creation_and_rescheduling_as_unavailable_and_writes_nothing()
    {
        // AC-096: a commitment that cannot be made safely is refused before a write begins.
        var w = new TestWorld();
        var starts = DateTimeOffset.Parse("2030-04-09T08:00:00Z");
        var lesson = await pg.Services(w)
            .Lessons.CreateAsync(w.Practical(starts), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        await using var other = pg.RuntimeDb();
        await using (await new UnitOfWork(other).BeginTransactionAsync(Guid.NewGuid(), true, default))
        {
            var create = Refusal(() =>
                pg.Services(w)
                    .Lessons.CreateAsync(
                        w.Practical(starts.AddDays(1)),
                        LessonKind.Practical,
                        Guid.NewGuid(),
                        w.Actor,
                        default
                    )
            );
            var move = Refusal(() =>
                pg.Services(w)
                    .Lessons.RescheduleAsync(
                        w.School,
                        lesson.LessonId,
                        new(1, starts.AddDays(2), starts.AddDays(2).AddMinutes(45), "Synthetic move"),
                        Guid.NewGuid(),
                        w.Actor,
                        default
                    )
            );
            Assert.That(await create, Is.EqualTo("RESERVATION_AUTHORITY_UNAVAILABLE"));
            Assert.That(await move, Is.EqualTo("RESERVATION_AUTHORITY_UNAVAILABLE"));
        }

        await using var db = pg.OwnerDb();
        var stored = await db.Lessons.IgnoreQueryFilters().Where(x => x.StudentId == w.Student).ToArrayAsync();
        Assert.That(
            stored.Select(x => (x.Id, x.StartsAt, x.Revision)),
            Is.EqualTo(new[] { (lesson.LessonId, starts, 1) })
        );
        // The slot is free as soon as the lock is: nothing was kept of the refused command.
        var retried = await pg.Services(w)
            .Lessons.CreateAsync(
                w.Practical(starts.AddDays(1)),
                LessonKind.Practical,
                Guid.NewGuid(),
                w.Actor,
                default
            );
        Assert.That(retried.Status, Is.EqualTo(LessonStatus.Scheduled));
    }

    [TestCase(true, "RESERVATION_AUTHORITY_UNAVAILABLE")]
    [TestCase(false, "DEPENDENCY_UNAVAILABLE")]
    public async Task Unreachable_database_is_a_service_unavailable_outcome(bool write, string expected)
    {
        const string nowhere =
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2;Pooling=false";
        await using var db = new SchedulingDbContext(
            new DbContextOptionsBuilder<SchedulingDbContext>().UseNpgsql(nowhere).Options
        );
        var reason = await Refusal(() => new UnitOfWork(db).BeginTransactionAsync(Guid.NewGuid(), write, default));
        Assert.That(reason, Is.EqualTo(expected));
    }

    private static async Task<string> Refusal<T>(Func<Task<T>> command)
    {
        try
        {
            await command();
            return "none";
        }
        catch (ServiceUnavailableException e)
        {
            return e.Reason.Code;
        }
        catch (Exception e)
        {
            return $"{e.GetType().Name} <- {e.InnerException?.GetType().Name}";
        }
    }

    [Test]
    public async Task Deactivation_reviews_are_found_across_schools_tenant_scoped_and_append_only()
    {
        var w = new TestWorld();
        var user = Guid.NewGuid();
        var lesson = await pg.Services(w)
            .Lessons.CreateAsync(
                w.Practical(DateTimeOffset.Parse("2030-01-15T08:00:00Z")),
                LessonKind.Practical,
                Guid.NewGuid(),
                w.Actor,
                default
            );
        w.Profiles = new(user, "Inactive", 2, null, w.Teacher, null);
        var reviews = pg.Create(w, pg.Reader, w.Clock).Reviews;
        var message = new UserDeactivatedEvent(Guid.NewGuid(), user, 2, w.Clock.Now, new string('c', 64));
        Assert.That(
            await reviews.ConsumeUserDeactivatedAsync(message, default),
            Is.EqualTo(new DeactivationOutcome("ReviewsRaised", 1))
        );
        Assert.That(
            await reviews.ConsumeUserDeactivatedAsync(message, default),
            Is.EqualTo(new DeactivationOutcome("ReviewsRaised", 1))
        );
        Assert.That(
            Convert.ToInt32(
                await PostgresFixture.Scalar(
                    pg.Owner,
                    $"SELECT count(*) FROM lesson_review WHERE target_id='{lesson.LessonId}'"
                )
            ),
            Is.EqualTo(1)
        );
        await using (var other = pg.RuntimeDb())
        await using (await new UnitOfWork(other).BeginTransactionAsync(Guid.NewGuid(), false, default))
        {
            Assert.That(await other.Set<LessonReview>().ToArrayAsync(), Is.Empty);
        }

        var open = await reviews.ListAsync(w.School, false, w.Actor, default);
        var resolved = await reviews.ResolveAsync(
            w.School,
            open.Single().ReviewId,
            new("Cancelled with the student"),
            w.Actor,
            default
        );
        Assert.That(resolved.ResolvedAt, Is.Not.Null);
        var scope = $"SELECT set_config('vairas.school_id','{w.School}',false);";
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(
                pg.Runtime,
                scope + $"UPDATE lesson_review SET resolution_note='rewritten' WHERE id='{resolved.ReviewId}'"
            )
        );
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(pg.Runtime, scope + $"DELETE FROM lesson_review WHERE id='{resolved.ReviewId}'")
        );
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(
                pg.Runtime,
                $"UPDATE integration_inbox SET outcome='Forged' WHERE event_id='{message.EventId}'"
            )
        );
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(
                pg.Owner,
                $"UPDATE integration_inbox SET outcome='Forged' WHERE event_id='{message.EventId}'"
            )
        );
        Assert.That(
            await PostgresFixture.Scalar(pg.Owner, $"SELECT status::text FROM lesson WHERE id='{lesson.LessonId}'"),
            Is.EqualTo("Scheduled")
        );
    }

    [Test]
    public async Task Migrations_are_repeatable_and_runtime_roles_are_isolated()
    {
        await using var db = pg.OwnerDb();
        await db.Database.MigrateAsync();
        Assert.That((await db.Database.GetAppliedMigrationsAsync()).Count(), Is.EqualTo(9));
        Assert.That(
            await PostgresFixture.Scalar(pg.Owner, "SELECT relrowsecurity FROM pg_class WHERE relname='lesson_review'"),
            Is.True
        );
        Assert.That(await PostgresFixture.Scalar(pg.Runtime, "SELECT count(*) FROM lesson"), Is.EqualTo(0L));
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(pg.Runtime, "CREATE TABLE forbidden(id integer)")
        );
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(pg.Authority, "SELECT actor_user_id FROM scheduling_operation")
        );
        Assert.ThrowsAsync<PostgresException>(async () => await PostgresFixture.Sql(pg.Worker, "SELECT * FROM lesson"));
    }

    [Test]
    public async Task Additional_lesson_reason_is_persisted_immutable_replayed_and_tenant_scoped()
    {
        const string reason = "Additional lesson: outstanding parking requirement";
        var w = new TestWorld();
        var s = pg.Services(w);
        var op = Guid.NewGuid();
        var start = DateTimeOffset.Parse("2030-01-16T08:00:00Z");
        var created = await s.Lessons.CreateAsync(
            w.Practical(start) with
            {
                Reason = " " + reason + " ",
            },
            LessonKind.Practical,
            op,
            w.Actor,
            default
        );
        Assert.That(created.Reason, Is.EqualTo(reason));
        // Exact retry replays the retained receipt from PostgreSQL; changed reason under the same operation is changed intent.
        Assert.That(
            await s.Lessons.CreateAsync(
                w.Practical(start) with
                {
                    Reason = reason,
                },
                LessonKind.Practical,
                op,
                w.Actor,
                default
            ),
            Is.EqualTo(created)
        );
        Assert.That(
            BusinessAssert
                .ThrowsBusinessAsync(async () =>
                    await s.Lessons.CreateAsync(
                        w.Practical(start) with
                        {
                            Reason = "Changed",
                        },
                        LessonKind.Practical,
                        op,
                        w.Actor,
                        default
                    )
                )!
                .Reason.Code,
            Is.EqualTo("IDEMPOTENCY_KEY_REUSED")
        );
        Assert.That(
            BusinessAssert
                .ThrowsBusinessAsync(async () =>
                    await s.Lessons.CreateAsync(w.Practical(start), LessonKind.Practical, op, w.Actor, default)
                )!
                .Reason.Code,
            Is.EqualTo("IDEMPOTENCY_KEY_REUSED")
        );
        Assert.That(
            (await s.Lessons.GetAsync(w.School, created.LessonId, w.Actor, default)).Reason,
            Is.EqualTo(reason)
        );
        Assert.That(
            await PostgresFixture.Scalar(
                pg.Owner,
                $"SELECT reason||'|'||enrollment_id FROM lesson WHERE id='{created.LessonId}'"
            ),
            Is.EqualTo(reason + "|" + w.Enrollment)
        );
        Assert.That(
            await PostgresFixture.Scalar(pg.Owner, $"SELECT reason FROM scheduling_operation WHERE id='{op}'"),
            Is.EqualTo(reason)
        );
        // A conflicting additional lesson is rejected and leaves no partial reason-bearing row.
        var conflict = Guid.NewGuid();
        Assert.That(
            BusinessAssert
                .ThrowsBusinessAsync(async () =>
                    await s.Lessons.CreateAsync(
                        w.Practical(start) with
                        {
                            Reason = reason,
                        },
                        LessonKind.Practical,
                        conflict,
                        w.Actor,
                        default
                    )
                )
                .HttpStatus(),
            Is.EqualTo(409)
        );
        Assert.That(
            Convert.ToInt32(
                await PostgresFixture.Scalar(pg.Owner, $"SELECT count(*) FROM lesson WHERE school_id='{w.School}'")
            ),
            Is.EqualTo(1)
        );
        // Runtime may not rewrite the reason; other tenants cannot see it; the database refuses theory or untrimmed reasons.
        var scope = $"SELECT set_config('vairas.school_id','{w.School}',false);";
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(
                pg.Runtime,
                scope + $"UPDATE lesson SET reason='rewritten' WHERE id='{created.LessonId}'"
            )
        );
        await using (var other = pg.RuntimeDb())
        await using (await new UnitOfWork(other).BeginTransactionAsync(Guid.NewGuid(), false, default))
        {
            Assert.That(await other.Set<Lesson>().SingleOrDefaultAsync(x => x.Id == created.LessonId), Is.Null);
        }

        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(pg.Owner, $"UPDATE lesson SET reason=' padded' WHERE id='{created.LessonId}'")
        );
        // AC-024: an additional theory lesson carries its reason as well.
        var theory = await s.Lessons.CreateAsync(
            w.Theory(start.AddHours(3)) with
            {
                Reason = "Repeat of the road signs topic",
            },
            LessonKind.Theory,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(
            await PostgresFixture.Scalar(pg.Owner, $"SELECT reason FROM lesson WHERE id='{theory.LessonId}'"),
            Is.EqualTo("Repeat of the road signs topic")
        );
    }

    [Test]
    public async Task Concurrent_cross_school_same_student_commits_at_most_one_booking()
    {
        var first = new TestWorld();
        var second = new TestWorld();
        var a = pg.Services(first);
        var b = pg.Services(second);
        var input = second.Practical() with { StudentId = first.Student };
        async Task<bool> Attempt(SchedulingServices service, CreateLessonCommand request, TestWorld w)
        {
            try
            {
                await service.Lessons.CreateAsync(request, LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
                return true;
            }
            catch (ConflictException)
            {
                return false;
            }
        }
        var outcomes = await Task.WhenAll(Attempt(a, first.Practical(), first), Attempt(b, input, second));
        Assert.That(outcomes.Count(x => x), Is.EqualTo(1));
        await using var db = pg.OwnerDb();
        Assert.That(await db.Set<Lesson>().CountAsync(x => x.StudentId == first.Student), Is.EqualTo(1));
    }

    [Test]
    public async Task One_hundred_independent_PostgreSQL_cross_school_reservation_pairs_have_one_winner()
    {
        // NFR-REL-01: repeated successful trials, never retries of failed assertions.
        // Every trial uses fresh schools/enrollments/resources and the same real PostgreSQL reservation authority.
        for (var trial = 0; trial < 100; trial++)
        {
            await Concurrent_cross_school_same_student_commits_at_most_one_booking();
        }

        TestContext.Progress.WriteLine(
            "NFR-REL-01: 100 pairs / 200 competing commands; all 100 trials retained exactly one committed lesson."
        );
    }

    [Test]
    public async Task Concurrent_identical_retry_returns_one_original_result()
    {
        var w = new TestWorld();
        var op = Guid.NewGuid();
        var values = await Task.WhenAll(
            Enumerable
                .Range(0, 6)
                .Select(_ =>
                    pg.Services(w).Lessons.CreateAsync(w.Practical(), LessonKind.Practical, op, w.Actor, default)
                )
        );
        Assert.That(values.Select(x => x.LessonId).Distinct().Count(), Is.EqualTo(1));
        await using var db = pg.OwnerDb();
        Assert.That(await db.Set<Lesson>().CountAsync(x => x.SchoolId == w.School), Is.EqualTo(1));
        Assert.That(await db.Set<OutboxMessage>().CountAsync(x => x.SchoolId == w.School), Is.EqualTo(1));
    }

    [Test]
    public async Task Completed_source_correction_is_atomic_with_old_actuals_and_outbox()
    {
        var w = new TestWorld();
        var s = pg.Services(w);
        var lesson = await s.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        await s.Lessons.CompleteAsync(
            w.School,
            lesson.LessonId,
            new(1, lesson.StartsAt, lesson.EndsAt),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var result = await s.Lessons.CorrectAsync(
            w.School,
            lesson.LessonId,
            new(2, lesson.StartsAt.AddMinutes(1), lesson.EndsAt.AddMinutes(1), "Verified correction"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var source = await s.Lessons.GetTrainingSourceAsync(w.School, lesson.LessonId, default);
        Assert.That(source.LessonRevision, Is.EqualTo(3));
        Assert.That(source.ActualStart, Is.EqualTo(result.ActualStart));
        await using var db = pg.OwnerDb();
        var history = await db.Set<LessonChange>().SingleAsync(x => x.LessonId == lesson.LessonId && x.Revision == 3);
        Assert.That(history.PreviousActualStart, Is.EqualTo(lesson.StartsAt));
        Assert.That(await db.Set<OutboxMessage>().CountAsync(x => x.AggregateId == lesson.LessonId), Is.EqualTo(3));
        Assert.ThrowsAsync<PostgresException>(async () =>
            await PostgresFixture.Sql(
                pg.Owner,
                $"UPDATE lesson_change SET previous_start=previous_start+interval '1 minute' WHERE lesson_id='{lesson.LessonId:D}'"
            )
        );
    }

    [Test]
    public async Task Failed_batch_confirmation_creates_no_partial_lessons_or_claims()
    {
        var w = new TestWorld();
        var s = pg.Services(w);
        var d = await s.Requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        await s.Requests.SubmitAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        var p = await s.Requests.GenerateAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        var chosen = p.Lessons.Single();
        var competitor = new TestWorld();
        await pg.Services(competitor)
            .Lessons.CreateAsync(
                competitor.Practical(chosen.StartsAt) with
                {
                    StudentId = w.Student,
                },
                LessonKind.Practical,
                Guid.NewGuid(),
                competitor.Actor,
                default
            );
        BusinessAssert.ThrowsBusinessAsync(async () =>
            await s.Requests.ConfirmAsync(w.School, d.RequestId, new(1), Guid.NewGuid(), w.Actor, default)
        );
        await using var db = pg.OwnerDb();
        Assert.That(await db.Set<Lesson>().CountAsync(x => x.SchoolId == w.School), Is.Zero);
        Assert.That(await db.Set<ReservationClaim>().CountAsync(x => x.SchoolId == w.School), Is.Zero);
    }

    [Test]
    public async Task Roster_prepare_protects_new_student_before_finalize_and_recovers_after_lost_ack()
    {
        var w = new TestWorld();
        var s = pg.Services(w);
        var lesson = await s.Lessons.CreateAsync(
            w.Theory(w.Clock.Now.AddDays(1)),
            LessonKind.Theory,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var p = new Participant(Guid.NewGuid(), Guid.NewGuid());
        var r = new PrepareSchoolTransitionCommand(
            w.School,
            Guid.NewGuid(),
            w.Actor.UserId,
            1,
            2,
            "Group",
            w.Group,
            w.Clock.Now,
            false,
            null,
            null,
            [new(lesson.LessonId, 1, 2, [p])]
        );
        var gate = pg.Services(w);
        await gate.Transitions.PrepareAsync(r, default);
        Assert.That((await gate.Transitions.PrepareAsync(r, default)).Status, Is.EqualTo("Prepared"));
        w.Decision = new(w.School, r.OperationId, 1, 2, Wire.Hash(r), true, "LocalApplied");
        await gate.Transitions.TransitionAsync(w.School, r.OperationId, "commit", default);
        Assert.That(
            (await gate.Transitions.TransitionAsync(w.School, r.OperationId, "commit", default)).Status,
            Is.EqualTo("Committed")
        );
        await using var db = pg.OwnerDb();
        Assert.That(
            (await db.Set<LessonParticipant>().SingleAsync(x => x.LessonId == lesson.LessonId && x.IsActive)).StudentId,
            Is.EqualTo(p.StudentId)
        );
    }

    [Test]
    public async Task Outbox_leases_are_exclusive_and_wrong_acknowledgement_cannot_publish()
    {
        var w = new TestWorld();
        await pg.Services(w).Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        await PostgresFixture.Sql(
            pg.Owner,
            "UPDATE outbox_message SET available_at='2040-01-01T00:00:00Z' WHERE published_at IS NULL"
        );
        await PostgresFixture.Sql(
            pg.Owner,
            $"UPDATE outbox_message SET available_at=clock_timestamp()-interval '1 minute' WHERE school_id='{w.School:D}'"
        );
        var store = new OutboxQueueRepository(pg.Worker);
        var claim = await store.ClaimAsync(default);
        Assert.That(claim, Is.Not.Null);
        Assert.That(await store.ClaimAsync(default), Is.Null);
        await store.FinishAsync(claim!.Id, Guid.NewGuid(), true, default);
        await using (var db = pg.OwnerDb())
        {
            Assert.That((await db.Set<OutboxMessage>().SingleAsync(x => x.Id == claim.Id)).PublishedAt, Is.Null);
        }

        await store.FinishAsync(claim.Id, claim.LeaseId!.Value, true, default);
        await using (var db = pg.OwnerDb())
        {
            Assert.That((await db.Set<OutboxMessage>().SingleAsync(x => x.Id == claim.Id)).PublishedAt, Is.Not.Null);
        }
    }

    [Test]
    public async Task Outbox_failure_backs_off_and_expired_lease_is_recoverable()
    {
        var w = new TestWorld();
        await pg.Services(w).Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        await PostgresFixture.Sql(
            pg.Owner,
            "UPDATE outbox_message SET available_at='2040-01-01T00:00:00Z' WHERE published_at IS NULL"
        );
        await PostgresFixture.Sql(
            pg.Owner,
            $"UPDATE outbox_message SET available_at=clock_timestamp()-interval '1 minute' WHERE school_id='{w.School}'"
        );
        var store = new OutboxQueueRepository(pg.Worker);
        var first = (await store.ClaimAsync(default))!;
        await PostgresFixture.Sql(
            pg.Owner,
            $"UPDATE outbox_message SET lease_until=clock_timestamp()-interval '1 minute' WHERE id='{first.Id}'"
        );
        var recovered = (await store.ClaimAsync(default))!;
        Assert.That(recovered.LeaseId, Is.Not.EqualTo(first.LeaseId));
        await store.FinishAsync(first.Id, first.LeaseId!.Value, true, default);
        await store.FinishAsync(recovered.Id, recovered.LeaseId!.Value, false, default);
        await using var db = pg.OwnerDb();
        var row = await db.Set<OutboxMessage>().SingleAsync(x => x.Id == recovered.Id);
        Assert.That(row.PublishedAt, Is.Null);
        Assert.That(row.AvailableAt, Is.GreaterThan(DateTimeOffset.UtcNow));
        Assert.That(row.Attempts, Is.EqualTo(2));
    }
}
