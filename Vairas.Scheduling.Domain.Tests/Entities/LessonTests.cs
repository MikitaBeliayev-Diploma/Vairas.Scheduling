namespace Vairas.Scheduling.Domain.Tests.Entities;

[TestFixture, Category("Unit")]
public sealed class LessonTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 6, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Start = new(2030, 1, 7, 8, 0, 0, TimeSpan.Zero);

    private static Lesson Practical()
    {
        return new Lesson
        {
            Id = Guid.NewGuid(),
            SchoolId = Guid.NewGuid(),
            Kind = LessonKind.Practical,
            BranchId = Guid.NewGuid(),
            TeacherId = Guid.NewGuid(),
            EnrollmentId = Guid.NewGuid(),
            StudentId = Guid.NewGuid(),
            VehicleId = Guid.NewGuid(),
            StartsAt = Start,
            EndsAt = Start.AddMinutes(45),
            Status = LessonStatus.Scheduled,
            Revision = 1,
            CreatedAt = Now,
            CategoryCode = "B",
        };
    }

    private static Lesson Theory()
    {
        var lesson = Practical();
        lesson.Kind = LessonKind.Theory;
        lesson.EnrollmentId = null;
        lesson.StudentId = null;
        lesson.VehicleId = null;
        lesson.GroupId = Guid.NewGuid();
        lesson.GroupMembershipRevision = 4;
        return lesson;
    }

    private static LessonParticipant Participant(Lesson lesson, Guid student)
    {
        return new LessonParticipant
        {
            LessonId = lesson.Id,
            EnrollmentId = Guid.NewGuid(),
            StudentId = student,
        };
    }

    [Test]
    public void A_material_change_records_how_the_lesson_was_and_advances_the_revision_once()
    {
        var lesson = Theory();
        lesson.Revision = 3;
        lesson.SeriesId = Guid.NewGuid();
        var operation = Guid.NewGuid();
        var (teacher, branch, series) = (lesson.TeacherId, lesson.BranchId, lesson.SeriesId);

        var change = lesson.BeginMaterialChange(3, operation, Now);

        Assert.Multiple(() =>
        {
            Assert.That(lesson.Revision, Is.EqualTo(4));
            Assert.That(change.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(change.SchoolId, Is.EqualTo(lesson.SchoolId));
            Assert.That(change.LessonId, Is.EqualTo(lesson.Id));
            Assert.That(change.OperationId, Is.EqualTo(operation));
            Assert.That(change.Revision, Is.EqualTo(4));
            Assert.That(change.PreviousStatus, Is.EqualTo(LessonStatus.Scheduled));
            Assert.That(change.PreviousActualStart, Is.Null);
            Assert.That(change.PreviousActualEnd, Is.Null);
            Assert.That(change.PreviousStart, Is.EqualTo(Start));
            Assert.That(change.PreviousEnd, Is.EqualTo(Start.AddMinutes(45)));
            Assert.That(change.PreviousTeacherId, Is.EqualTo(teacher));
            Assert.That(change.PreviousVehicleId, Is.Null);
            Assert.That(change.PreviousBranchId, Is.EqualTo(branch));
            Assert.That(change.PreviousSeriesId, Is.EqualTo(series));
            Assert.That(change.PreviousGroupMembershipRevision, Is.EqualTo(4));
            Assert.That(change.ChangedAt, Is.EqualTo(Now));
        });
    }

    [Test]
    public void A_material_change_of_a_stale_revision_is_refused_and_leaves_the_lesson_as_it_was()
    {
        var lesson = Practical();
        lesson.Revision = 2;

        Assert.That(
            () => lesson.BeginMaterialChange(1, Guid.NewGuid(), Now),
            Throws.InvalidOperationException.With.Message.StartsWith("Stale lesson revision")
        );
        Assert.That(lesson.Revision, Is.EqualTo(2));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void A_material_change_needs_a_positive_expected_revision(int expected)
    {
        var lesson = Practical();

        Assert.That(
            () => lesson.BeginMaterialChange(expected, Guid.NewGuid(), Now),
            Throws.TypeOf<ArgumentOutOfRangeException>()
        );
    }

    [Test]
    public void A_material_change_needs_the_operation_that_makes_it()
    {
        var lesson = Practical();

        Assert.That(() => lesson.BeginMaterialChange(1, Guid.Empty, Now), Throws.ArgumentException);
        Assert.That(lesson.Revision, Is.EqualTo(1));
    }

    [Test]
    public void A_practical_lesson_claims_its_teacher_its_learner_and_its_vehicle()
    {
        var lesson = Practical();
        var operation = Guid.NewGuid();

        var claims = lesson.ClaimResources([], operation, Now);

        Assert.That(
            claims.Select(x => (x.ResourceKind, x.ResourceKey)),
            Is.EquivalentTo(
                new[]
                {
                    (ResourceKinds.Instructor, lesson.TeacherId),
                    (ResourceKinds.Student, lesson.StudentId!.Value),
                    (ResourceKinds.Vehicle, lesson.VehicleId!.Value),
                }
            )
        );
        Assert.Multiple(() =>
        {
            foreach (var claim in claims)
            {
                Assert.That(claim.Id, Is.Not.EqualTo(Guid.Empty));
                Assert.That(claim.SchoolId, Is.EqualTo(lesson.SchoolId));
                Assert.That(claim.OperationId, Is.EqualTo(operation));
                Assert.That(claim.LessonId, Is.EqualTo(lesson.Id));
                Assert.That(claim.AssessmentAppointmentId, Is.Null);
                Assert.That(claim.StartsAt, Is.EqualTo(lesson.StartsAt));
                Assert.That(claim.EndsAt, Is.EqualTo(lesson.EndsAt));
                Assert.That(claim.Status, Is.EqualTo(ReservationStatus.Active));
                Assert.That(claim.CreatedAt, Is.EqualTo(Now));
                Assert.That(claim.ReleasedAt, Is.Null);
            }
        });
    }

    [Test]
    public void A_theory_lesson_claims_its_teacher_its_group_and_every_learner_once()
    {
        var lesson = Theory();
        var (first, second) = (Guid.NewGuid(), Guid.NewGuid());
        LessonParticipant[] participants =
        [
            Participant(lesson, first),
            Participant(lesson, second),
            Participant(lesson, first),
        ];

        var claims = lesson.ClaimResources(participants, Guid.NewGuid(), Now);

        Assert.That(
            claims.Select(x => (x.ResourceKind, x.ResourceKey)),
            Is.EquivalentTo(
                new[]
                {
                    (ResourceKinds.Instructor, lesson.TeacherId),
                    (ResourceKinds.Group, lesson.GroupId!.Value),
                    (ResourceKinds.Student, first),
                    (ResourceKinds.Student, second),
                }
            )
        );
    }

    [Test]
    public void A_lesson_that_does_not_end_after_it_starts_claims_nothing()
    {
        var lesson = Practical();
        lesson.EndsAt = lesson.StartsAt;

        Assert.That(
            () => lesson.ClaimResources([], Guid.NewGuid(), Now),
            Throws.InvalidOperationException.With.Message.EqualTo("INVALID_CLAIM_INPUT")
        );
    }

    [Test]
    public void A_claim_needs_the_operation_that_makes_it()
    {
        Assert.That(
            () => Practical().ClaimResources([], Guid.Empty, Now),
            Throws.InvalidOperationException.With.Message.EqualTo("INVALID_CLAIM_INPUT")
        );
    }

    [Test]
    public void A_theory_lesson_without_learners_claims_nothing()
    {
        Assert.That(
            () => Theory().ClaimResources([], Guid.NewGuid(), Now),
            Throws.InvalidOperationException.With.Message.EqualTo("INVALID_CLAIM_INPUT")
        );
    }

    [Test]
    public void A_practical_lesson_takes_its_learner_from_the_lesson_and_not_from_participants()
    {
        var lesson = Practical();
        var withParticipants = Practical();
        lesson.StudentId = null;

        Assert.That(
            () => lesson.ClaimResources([], Guid.NewGuid(), Now),
            Throws.InvalidOperationException.With.Message.EqualTo("INVALID_CLAIM_INPUT")
        );
        Assert.That(
            () => withParticipants.ClaimResources([Participant(withParticipants, Guid.NewGuid())], Guid.NewGuid(), Now),
            Throws.InvalidOperationException.With.Message.EqualTo("INVALID_CLAIM_INPUT")
        );
    }

    [Test]
    public void A_practical_lesson_without_a_vehicle_claims_nothing()
    {
        var lesson = Practical();
        lesson.VehicleId = null;

        Assert.That(
            () => lesson.ClaimResources([], Guid.NewGuid(), Now),
            Throws.InvalidOperationException.With.Message.EqualTo("VEHICLE_REQUIRED")
        );
    }

    [Test]
    public void A_theory_lesson_without_a_group_claims_nothing()
    {
        var lesson = Theory();
        lesson.GroupId = null;

        Assert.That(
            () => lesson.ClaimResources([Participant(lesson, Guid.NewGuid())], Guid.NewGuid(), Now),
            Throws.InvalidOperationException.With.Message.EqualTo("GROUP_REQUIRED")
        );
    }
}
