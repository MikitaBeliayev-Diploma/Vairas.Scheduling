using System.Linq.Expressions;
using Vairas.Scheduling.Business;

namespace Vairas.Scheduling.Tests;

internal sealed class TestWorld
    : ISchoolManagementClient,
        IVehicleManagementClient,
        ILearningTrackingClient,
        IChatBackendClient,
        IUserManagementClient,
        IReservationAuthority
{
    public readonly Guid School = Guid.NewGuid(),
        Student = Guid.NewGuid(),
        Enrollment = Guid.NewGuid(),
        Teacher = Guid.NewGuid(),
        Branch = Guid.NewGuid(),
        Vehicle = Guid.NewGuid(),
        Group = Guid.NewGuid(),
        Programme = Guid.NewGuid();
    public readonly TestClock Clock = new();
    public readonly TestDatabase Store = new();
    public SchedulingActor Actor { get; set; } =
        new(Guid.NewGuid(), Guid.NewGuid(), null, null, "Web", null, DateTimeOffset.Parse("2030-01-10T15:00:00Z"));
    public bool ParticipantsEligible = true;
    public bool Allowed = true,
        Admin = true,
        RuleOwner = true,
        Correct = true,
        VehicleEligible = true,
        VehicleGate = true,
        PlanComplete = true,
        AssessmentAllowed = true,
        LegalAssessment = true;
    public long SchoolRevision = 1,
        MembershipRevision = 1;
    public int Reads,
        Confirms;
    public string PlanVersion = "1";
    public SchoolDecision? Decision;
    public Participant[] Participants;
    public LearningPlan? PlanOverride;
    public VairasBaseException? PlanRefusal { get; set; }

    public TestWorld()
    {
        Actor = Actor with { TeacherId = Teacher, StudentId = Student };
        Participants = [new(Enrollment, Student)];
        SeedRules();
    }

    public SchedulingServices Services => Store.Create(this, Clock, new SchedulingOptions());

    public CreateLessonCommand Practical(DateTimeOffset? start = null) =>
        new(
            School,
            Branch,
            Teacher,
            "B",
            start ?? DateTimeOffset.Parse("2030-01-07T08:00:00Z"),
            (start ?? DateTimeOffset.Parse("2030-01-07T08:00:00Z")).AddMinutes(45),
            Enrollment,
            Student,
            Vehicle
        );

    public CreateLessonCommand Theory(DateTimeOffset? start = null) =>
        Practical(start) with
        {
            EnrollmentId = null,
            StudentId = null,
            VehicleId = null,
            GroupId = Group,
        };

    public SchedulingRequestInputs Inputs =>
        new(
            School,
            Programme,
            [Enrollment],
            [Group],
            [Teacher],
            [Vehicle],
            new(2030, 1, 7),
            new(2030, 1, 9),
            null,
            [new(DateTimeOffset.Parse("2030-01-07T00:00:00Z"), DateTimeOffset.Parse("2030-01-10T00:00:00Z"))]
        );
    public CreateLessonCommand? LastSchoolRequest;
    public bool? LastAllocating;

    public Task<SchoolSnapshot> SchoolAsync(
        CreateLessonCommand r,
        SchedulingActor a,
        CancellationToken ct,
        bool allocating = true
    ) =>
        Task.FromResult(
            (LastAllocating = allocating) is null || (LastSchoolRequest = r) is null
                ? null!
                : new SchoolSnapshot(
                    r.SchoolId,
                    SchoolRevision,
                    a.UserId,
                    r.TeacherId,
                    r.BranchId,
                    Allowed && ParticipantsEligible,
                    Admin,
                    RuleOwner,
                    Correct,
                    true,
                    true,
                    r.EnrollmentId,
                    r.StudentId,
                    r.GroupId,
                    r.GroupId is null ? null : MembershipRevision,
                    r.Category,
                    r.GroupId is null ? [] : Participants,
                    r.StartsAt,
                    r.EndsAt,
                    Clock.Now.AddMinutes(1)
                )
        );

    public Task<SchoolSnapshot> AccessAsync(Guid school, SchedulingActor a, CancellationToken ct) =>
        Task.FromResult(
            new SchoolSnapshot(
                school,
                SchoolRevision,
                a.UserId,
                Guid.Empty,
                Guid.Empty,
                Allowed,
                Admin,
                RuleOwner,
                Correct,
                false,
                true,
                null,
                null,
                null,
                null,
                "",
                [],
                default,
                default,
                Clock.Now.AddMinutes(1)
            )
        );

    public Task<VehicleSnapshot> VehicleAsync(CreateLessonCommand r, CancellationToken ct) =>
        Task.FromResult(
            new VehicleSnapshot(
                r.VehicleId!.Value,
                r.SchoolId,
                r.TeacherId,
                r.BranchId,
                r.Category,
                1,
                VehicleEligible,
                VehicleGate,
                Clock.Now.AddMinutes(1)
            )
        );

    public Task<LearningPlan> PlanAsync(SchedulingRequestInputs inputs, SchedulingActor a, CancellationToken ct) =>
        PlanRefusal is not null
            ? Task.FromException<LearningPlan>(PlanRefusal)
            : Task.FromResult(
                PlanOverride
                    ?? new LearningPlan(
                        School,
                        Programme,
                        PlanVersion,
                        PlanComplete,
                        [
                            new(
                                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                                LessonKind.Practical,
                                45,
                                1,
                                [Practical(), Practical(DateTimeOffset.Parse("2030-01-08T08:00:00Z"))]
                            ),
                            new(
                                Guid.Parse("00000000-0000-0000-0000-000000000002"),
                                LessonKind.Theory,
                                45,
                                1,
                                [Theory(DateTimeOffset.Parse("2030-01-09T08:00:00Z"))]
                            ),
                        ]
                    )
            );

    public Task<AssessmentEvidence> AssessmentAsync(
        CreateAssessmentAppointmentCommand r,
        SchedulingActor a,
        CancellationToken ct
    ) =>
        Task.FromResult(
            new AssessmentEvidence(
                r.SchoolId,
                r.EnrollmentId,
                r.AssessmentDefinitionVersionId,
                r.ReadinessEvaluationId,
                Student,
                r.VehicleId is null ? LessonKind.Theory : LessonKind.Practical,
                "B",
                AssessmentAllowed,
                LegalAssessment,
                Clock.Now.AddMinutes(1)
            )
        );

    public bool RequirementOutstanding = true;
    public int RequirementChecks;

    public Task<TrainingRequirementEvidence> RequirementAsync(
        Guid school,
        Guid enrollment,
        LessonKind kind,
        SchedulingActor a,
        CancellationToken ct
    )
    {
        RequirementChecks++;
        return Task.FromResult(
            new TrainingRequirementEvidence(school, enrollment, kind, RequirementOutstanding, Clock.Now.AddMinutes(1))
        );
    }

    public Task<DateTimeOffset> ConfirmAsync(SchedulingActor a, Guid op, string fingerprint, CancellationToken ct)
    {
        Confirms++;
        return Task.FromResult(Clock.Now.AddMinutes(-1));
    }

    /// <summary>The world has no Chat service; a test that needs a confirmed action puts <see cref="ConfirmedOwners"/> in front.</summary>
    public Task<LessonAuthorization> AuthorizeActionAsync(LessonAuthorizationQuery query, CancellationToken ct) =>
        throw new ServiceUnavailableException(FailureReasons.ConfirmedActionsNotConfigured);

    public Task ConfirmRuleScopeAsync(PublishSchedulingRuleCommand r, SchedulingActor a, CancellationToken ct) =>
        Task.CompletedTask;

    public HashSet<Guid> ForeignReferences { get; } = [];
    public HashSet<Guid> EndedTeachers { get; } = [];

    public Task<string[]> ConfirmDraftReferencesAsync(
        SchedulingRequestInputs d,
        SchedulingActor a,
        CancellationToken ct
    ) =>
        new[] { d.EnrollmentIds, d.GroupIds, d.TeacherIds, d.VehicleIds }.Any(ids =>
            ids?.Any(ForeignReferences.Contains) == true
        )
            ? throw new ForbiddenException(FailureReasons.AccessDenied)
            : Task.FromResult(
                (d.TeacherIds ?? []).Any(EndedTeachers.Contains)
                    ? new[] { "Planning:TEACHER_NOT_CURRENT" }
                    : Array.Empty<string>()
            );

    public UserRoleProfiles? Profiles = null;

    public Task<UserRoleProfiles> UserProfilesAsync(Guid user, CancellationToken ct) =>
        Task.FromResult(Profiles ?? throw new NotFoundException(FailureReasons.NotFound));

    public ILessonReviewService Reviews => Services.Reviews;

    public Task RequireOwnershipAsync(Guid school, Guid vehicle, CancellationToken ct) => Task.CompletedTask;

    public Task<SchoolDecision> DecisionAsync(Guid school, Guid operation, CancellationToken ct) =>
        Task.FromResult(Decision ?? throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable));

    public Task<IReadOnlyList<Session>> ReadAsync(
        Guid school,
        IReadOnlyCollection<Guid> students,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct,
        IReadOnlyCollection<Guid>? instructors = null,
        IReadOnlyCollection<Guid>? vehicles = null
    )
    {
        Reads++;
        var rows = Store
            .Rows.OfType<Lesson>()
            .Where(x => x.Status != LessonStatus.Cancelled && x.StartsAt < to && x.EndsAt > from)
            .Select(x =>
                SchedulingRules.Session(
                    x,
                    x.Kind == LessonKind.Practical
                        ? [x.StudentId!.Value]
                        : Store
                            .Rows.OfType<LessonParticipant>()
                            .Where(p => p.LessonId == x.Id && p.IsActive)
                            .Select(p => p.StudentId)
                            .ToArray()
                )
            )
            .ToArray();
        return Task.FromResult<IReadOnlyList<Session>>(
            rows.Where(x =>
                    x.SchoolId == school
                    || x.StudentIds.Intersect(students).Any()
                    || (instructors ?? []).Contains(x.TeacherId)
                    || x.VehicleId is Guid v && (vehicles ?? []).Contains(v)
                )
                .ToArray()
        );
    }

    public void SeedRules()
    {
        foreach (var code in RuleCodes.MandatoryLegal)
        {
            var limit = code switch
            {
                RuleCodes.LegalTrainingHourMinutes => 45m,
                RuleCodes.LegalMaxPracticalMinutesPerDay => 135m,
                RuleCodes.LegalMaxTheoryMinutesPerDay => 180m,
                RuleCodes.LegalMinimumBreakMinutes => 15m,
                _ => (decimal?)null,
            };
            Store.Rows.Add(
                new SchedulingRuleVersion
                {
                    Id = Guid.NewGuid(),
                    RuleId = Guid.NewGuid(),
                    Revision = 1,
                    SourceKind = "Legal",
                    RuleCode = code,
                    Severity = "Hard",
                    OverridePolicy = "Locked",
                    ScopeKind = "School",
                    NumericLimit = limit,
                    Unit = limit.HasValue ? "Minutes" : null,
                    EffectiveFrom = DateTimeOffset.Parse("2020-01-01T00:00:00Z"),
                    SourceReference = "urn:synthetic:policy",
                    VerificationStatus = "Verified",
                    CreatedByUserId = Actor.UserId,
                    DecidedByUserId = Actor.UserId,
                    CreatedAt = Clock.Now,
                    DecidedAt = Clock.Now,
                }
            );
        }
    }
}
