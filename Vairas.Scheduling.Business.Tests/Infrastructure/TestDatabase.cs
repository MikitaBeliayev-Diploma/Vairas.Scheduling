namespace Vairas.Scheduling.Business.Tests.Infrastructure;

/// <summary>
/// The database of the unit tests: rows in memory behind Moq doubles of the repositories and of the unit of work.
/// A transaction works on its own copy of the rows and sees the rows of its school and the rows that belong to no
/// school; a commit of a writing transaction makes the copy the stored state, anything else is dropped. Only one
/// transaction is open at a time, as on the real database context.
/// </summary>
public sealed class TestDatabase
{
    private readonly Mock<IUnitOfWork> unitOfWork = new(MockBehavior.Strict);
    private readonly Mock<ILessonRepository> lessonRepository = new(MockBehavior.Strict);
    private readonly Mock<IAssessmentAppointmentRepository> assessmentAppointmentRepository = new(MockBehavior.Strict);
    private readonly Mock<IReservationClaimRepository> reservationClaimRepository = new(MockBehavior.Strict);
    private readonly Mock<ISchedulingOperationRepository> schedulingOperationRepository = new(MockBehavior.Strict);
    private readonly Mock<ISchedulingRequestRepository> schedulingRequestRepository = new(MockBehavior.Strict);
    private readonly Mock<ICandidateLessonRepository> candidateLessonRepository = new(MockBehavior.Strict);
    private readonly Mock<ISchedulingRuleVersionRepository> schedulingRuleVersionRepository = new(MockBehavior.Strict);
    private readonly Mock<IVehicleBlockRepository> vehicleBlockRepository = new(MockBehavior.Strict);
    private readonly Mock<IGateCommandRepository> gateCommandRepository = new(MockBehavior.Strict);
    private readonly Mock<ISchoolTransitionRepository> schoolTransitionRepository = new(MockBehavior.Strict);
    private readonly Mock<ILessonReviewRepository> lessonReviewRepository = new(MockBehavior.Strict);
    private readonly Mock<IIntegrationInboxRepository> integrationInboxRepository = new(MockBehavior.Strict);
    private readonly Mock<IOutboxMessageRepository> outboxMessageRepository = new(MockBehavior.Strict);

    /// <summary>The rows of the open transaction; none outside one.</summary>
    private List<object>? current;
    private Guid school;

    /// <summary>The committed rows of every school.</summary>
    public List<object> Rows = [];

    public TestDatabase()
    {
        SetUpUnitOfWork();
        SetUpLessonRepository();
        SetUpAssessmentAppointmentRepository();
        SetUpReservationClaimRepository();
        SetUpSchedulingOperationRepository();
        SetUpSchedulingRequestRepository();
        SetUpCandidateLessonRepository();
        SetUpSchedulingRuleVersionRepository();
        SetUpVehicleBlockRepository();
        SetUpGateCommandRepository();
        SetUpSchoolTransitionRepository();
        SetUpLessonReviewRepository();
        SetUpIntegrationInboxRepository();
        SetUpOutboxMessageRepository();
    }

    /// <summary>Builds the services on these doubles; whatever else they need is passed in.</summary>
    public SchedulingServices Create(params object[] dependencies)
    {
        var services = new ServiceCollection();
        services.AddBusiness();
        services.AddSingleton(unitOfWork.Object);
        services.AddSingleton(lessonRepository.Object);
        services.AddSingleton(assessmentAppointmentRepository.Object);
        services.AddSingleton(reservationClaimRepository.Object);
        services.AddSingleton(schedulingOperationRepository.Object);
        services.AddSingleton(schedulingRequestRepository.Object);
        services.AddSingleton(candidateLessonRepository.Object);
        services.AddSingleton(schedulingRuleVersionRepository.Object);
        services.AddSingleton(vehicleBlockRepository.Object);
        services.AddSingleton(gateCommandRepository.Object);
        services.AddSingleton(schoolTransitionRepository.Object);
        services.AddSingleton(lessonReviewRepository.Object);
        services.AddSingleton(integrationInboxRepository.Object);
        services.AddSingleton(outboxMessageRepository.Object);
        AddDependencies(services, dependencies);
        return new SchedulingServices(services.BuildServiceProvider().CreateScope().ServiceProvider);
    }

    /// <summary>
    /// Offers each object under its own type, the types it derives from and the interfaces it implements. An
    /// object that stands for other services offers its mocks instead of itself. When two objects implement the
    /// same interface, the later one is used.
    /// </summary>
    public static void AddDependencies(IServiceCollection services, object[] dependencies)
    {
        var offered = dependencies.SelectMany(x => x is ITestDoubles source ? source.Doubles : [x]);
        foreach (var dependency in offered)
        {
            for (var type = dependency.GetType(); type is not null && type != typeof(object); type = type.BaseType)
            {
                services.AddSingleton(type, dependency);
            }

            foreach (var contract in dependency.GetType().GetInterfaces())
            {
                services.AddSingleton(contract, dependency);
            }
        }
    }

    private List<object> Current =>
        current ?? throw new InvalidOperationException("The rows are read and written inside a transaction.");

    /// <summary>The rows the row-level security would show: those of the school of the transaction and those of no school.</summary>
    private IEnumerable<T> Of<T>()
        where T : class
    {
        var property = typeof(T).GetProperty("SchoolId");
        return Current.OfType<T>().Where(x => property?.GetValue(x) is not Guid owner || owner == school);
    }

    private static Task<T?> One<T>(IEnumerable<T> rows)
        where T : class
    {
        return Task.FromResult(rows.SingleOrDefault());
    }

    private static Task<IReadOnlyList<T>> List<T>(IEnumerable<T> rows)
    {
        return Task.FromResult<IReadOnlyList<T>>(rows.ToArray());
    }

    private static object Copy(object row)
    {
        return JsonSerializer.Deserialize(Wire.Save(row), row.GetType(), Wire.Json)!;
    }

    private Task<IUnitOfWorkTransaction> Begin(Guid schoolId, bool write)
    {
        if (current is not null)
        {
            throw new InvalidOperationException("A transaction is already open.");
        }

        current = Rows.Select(Copy).ToList();
        school = schoolId;
        var transaction = new Mock<IUnitOfWorkTransaction>(MockBehavior.Strict);
        transaction.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        transaction
            .Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                if (write)
                {
                    Rows = Current;
                }

                return Task.CompletedTask;
            });
        transaction
            .Setup(x => x.DisposeAsync())
            .Returns(() =>
            {
                current = null;
                return ValueTask.CompletedTask;
            });
        return Task.FromResult(transaction.Object);
    }

    private void SetUpUnitOfWork()
    {
        unitOfWork
            .Setup(x => x.BeginTransactionAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns((Guid schoolId, bool write, CancellationToken _) => Begin(schoolId, write));
        unitOfWork
            .Setup(x => x.BeginSharedTransactionAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns((bool write, CancellationToken _) => Begin(Guid.Empty, write));
    }

    private void SetUpLessonRepository()
    {
        lessonRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid lessonId, CancellationToken _) =>
                    One(Of<Lesson>().Where(x => x.Id == lessonId && x.SchoolId == schoolId))
            );
        lessonRepository
            .Setup(x =>
                x.FindScheduledEndingAfterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid schoolId, Guid lessonId, DateTimeOffset moment, CancellationToken _) =>
                    One(
                        Of<Lesson>()
                            .Where(x =>
                                x.Id == lessonId
                                && x.SchoolId == schoolId
                                && x.Status == LessonStatus.Scheduled
                                && x.EndsAt > moment
                            )
                    )
            );
        lessonRepository
            .Setup(x =>
                x.ListScheduledEndingAfterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid schoolId, DateTimeOffset moment, CancellationToken _) =>
                    List(
                        Of<Lesson>()
                            .Where(x =>
                                x.SchoolId == schoolId && x.Status == LessonStatus.Scheduled && x.EndsAt > moment
                            )
                    )
            );
        lessonRepository
            .Setup(x =>
                x.ListNotCancelledAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (
                    Guid schoolId,
                    IReadOnlyCollection<Guid> enrollmentIds,
                    IReadOnlyCollection<Guid> groupIds,
                    CancellationToken _
                ) =>
                    List(
                        Of<Lesson>()
                            .Where(x =>
                                x.SchoolId == schoolId
                                && x.Status != LessonStatus.Cancelled
                                && (
                                    x.EnrollmentId != null && enrollmentIds.Contains(x.EnrollmentId.Value)
                                    || x.GroupId != null && groupIds.Contains(x.GroupId.Value)
                                )
                            )
                    )
            );
        lessonRepository
            .Setup(x =>
                x.ListOverlappingAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid schoolId, DateTimeOffset from, DateTimeOffset to, CancellationToken _) =>
                    List(Of<Lesson>().Where(x => x.SchoolId == schoolId && x.StartsAt < to && x.EndsAt > from))
            );
        lessonRepository
            .Setup(x =>
                x.ListOverlappingOfPersonAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<Guid?>(),
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (
                    Guid schoolId,
                    DateTimeOffset from,
                    DateTimeOffset to,
                    Guid? teacherId,
                    Guid? studentId,
                    IReadOnlyCollection<Guid> groupLessonIds,
                    CancellationToken _
                ) =>
                    List(
                        Of<Lesson>()
                            .Where(x =>
                                x.SchoolId == schoolId
                                && x.StartsAt < to
                                && x.EndsAt > from
                                && (
                                    teacherId != null && x.TeacherId == teacherId
                                    || studentId != null && (x.StudentId == studentId || groupLessonIds.Contains(x.Id))
                                )
                            )
                    )
            );
        lessonRepository
            .Setup(x => x.ListParticipantsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid lessonId, CancellationToken _) => List(Of<LessonParticipant>().Where(x => x.LessonId == lessonId))
            );
        lessonRepository
            .Setup(x => x.ListActiveParticipantsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid lessonId, CancellationToken _) =>
                    List(Of<LessonParticipant>().Where(x => x.LessonId == lessonId && x.IsActive))
            );
        lessonRepository
            .Setup(x => x.ListActiveParticipationsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid studentId, CancellationToken _) =>
                    List(Of<LessonParticipant>().Where(x => x.StudentId == studentId && x.IsActive))
            );
        lessonRepository
            .Setup(x => x.ListChangesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid lessonId, CancellationToken _) =>
                    List(Of<LessonChange>().Where(x => x.SchoolId == schoolId && x.LessonId == lessonId))
            );
        lessonRepository.Setup(x => x.Add(It.IsAny<Lesson>())).Callback((Lesson row) => Current.Add(row));
        lessonRepository
            .Setup(x => x.AddParticipant(It.IsAny<LessonParticipant>()))
            .Callback((LessonParticipant row) => Current.Add(row));
        lessonRepository
            .Setup(x => x.AddChange(It.IsAny<LessonChange>()))
            .Callback((LessonChange row) => Current.Add(row));
    }

    private void SetUpAssessmentAppointmentRepository()
    {
        assessmentAppointmentRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid appointmentId, CancellationToken _) =>
                    One(Of<AssessmentAppointment>().Where(x => x.Id == appointmentId && x.SchoolId == schoolId))
            );
        assessmentAppointmentRepository
            .Setup(x =>
                x.FindScheduledEndingAfterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid schoolId, Guid appointmentId, DateTimeOffset moment, CancellationToken _) =>
                    One(
                        Of<AssessmentAppointment>()
                            .Where(x =>
                                x.Id == appointmentId
                                && x.SchoolId == schoolId
                                && x.Status == LessonStatus.Scheduled
                                && x.EndsAt > moment
                            )
                    )
            );
        assessmentAppointmentRepository
            .Setup(x =>
                x.AnyScheduledInBranchEndingAfterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid schoolId, Guid branchId, DateTimeOffset moment, CancellationToken _) =>
                    Task.FromResult(
                        Of<AssessmentAppointment>()
                            .Any(x =>
                                x.SchoolId == schoolId
                                && x.BranchId == branchId
                                && x.Status == LessonStatus.Scheduled
                                && x.EndsAt > moment
                            )
                    )
            );
        assessmentAppointmentRepository
            .Setup(x => x.ListOfEnrollmentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid enrollmentId, CancellationToken _) =>
                    List(
                        Of<AssessmentAppointment>().Where(x => x.SchoolId == schoolId && x.EnrollmentId == enrollmentId)
                    )
            );
        assessmentAppointmentRepository
            .Setup(x => x.Add(It.IsAny<AssessmentAppointment>()))
            .Callback((AssessmentAppointment row) => Current.Add(row));
    }

    private void SetUpReservationClaimRepository()
    {
        reservationClaimRepository
            .Setup(x =>
                x.ListActiveOfVehicleEndingAfterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid vehicleId, DateTimeOffset moment, CancellationToken _) =>
                    List(
                        Of<ReservationClaim>()
                            .Where(x =>
                                x.ResourceKind == "Vehicle"
                                && x.ResourceKey == vehicleId
                                && x.Status == ReservationStatus.Active
                                && x.EndsAt > moment
                            )
                    )
            );
        reservationClaimRepository
            .Setup(x =>
                x.ListActiveEndingAfterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid schoolId, DateTimeOffset moment, CancellationToken _) =>
                    List(
                        Of<ReservationClaim>()
                            .Where(x =>
                                x.SchoolId == schoolId && x.Status == ReservationStatus.Active && x.EndsAt > moment
                            )
                    )
            );
        reservationClaimRepository
            .Setup(x => x.ListActiveOfLessonAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid lessonId, CancellationToken _) =>
                    List(
                        Of<ReservationClaim>()
                            .Where(x => x.LessonId == lessonId && x.Status == ReservationStatus.Active)
                    )
            );
        reservationClaimRepository
            .Setup(x => x.ListActiveOfLessonStudentsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid lessonId, CancellationToken _) =>
                    List(
                        Of<ReservationClaim>()
                            .Where(x =>
                                x.LessonId == lessonId
                                && x.ResourceKind == "Student"
                                && x.Status == ReservationStatus.Active
                            )
                    )
            );
        reservationClaimRepository
            .Setup(x =>
                x.ListActiveOfLessonByOperationAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())
            )
            .Returns(
                (Guid lessonId, Guid operationId, CancellationToken _) =>
                    List(
                        Of<ReservationClaim>()
                            .Where(x =>
                                x.LessonId == lessonId
                                && x.OperationId == operationId
                                && x.Status == ReservationStatus.Active
                            )
                    )
            );
        reservationClaimRepository
            .Setup(x => x.ListActiveOfAppointmentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid appointmentId, CancellationToken _) =>
                    List(
                        Of<ReservationClaim>()
                            .Where(x =>
                                x.AssessmentAppointmentId == appointmentId && x.Status == ReservationStatus.Active
                            )
                    )
            );
        reservationClaimRepository
            .Setup(x => x.ListOfLessonsByOperationAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid operationId, CancellationToken _) =>
                    List(Of<ReservationClaim>().Where(x => x.OperationId == operationId && x.LessonId != null))
            );
        reservationClaimRepository
            .Setup(x => x.Add(It.IsAny<ReservationClaim>()))
            .Callback((ReservationClaim row) => Current.Add(row));
    }

    private void SetUpSchedulingOperationRepository()
    {
        schedulingOperationRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid operationId, CancellationToken _) =>
                    One(Of<SchedulingOperation>().Where(x => x.Id == operationId))
            );
        schedulingOperationRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid operationId, CancellationToken _) =>
                    One(Of<SchedulingOperation>().Where(x => x.Id == operationId && x.SchoolId == schoolId))
            );
        schedulingOperationRepository
            .Setup(x =>
                x.ListCommittedOfRequestAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (Guid schoolId, Guid requestId, string actionType, CancellationToken _) =>
                    List(
                        Of<SchedulingOperation>()
                            .Where(x =>
                                x.SchoolId == schoolId
                                && x.RequestId == requestId
                                && x.ActionType == actionType
                                && x.Status == OperationStatus.Committed
                            )
                    )
            );
        schedulingOperationRepository
            .Setup(x => x.Add(It.IsAny<SchedulingOperation>()))
            .Callback((SchedulingOperation row) => Current.Add(row));
        schedulingOperationRepository
            .Setup(x => x.AddRule(It.IsAny<SchedulingOperationRule>()))
            .Callback((SchedulingOperationRule row) => Current.Add(row));
    }

    private void SetUpSchedulingRequestRepository()
    {
        schedulingRequestRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid requestId, int revision, CancellationToken _) =>
                    One(
                        Of<SchedulingRequest>()
                            .Where(x => x.SchoolId == schoolId && x.Id == requestId && x.Revision == revision)
                    )
            );
        schedulingRequestRepository
            .Setup(x => x.ListRevisionsAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid requestId, CancellationToken _) =>
                    List(Of<SchedulingRequest>().Where(x => x.Id == requestId && x.SchoolId == schoolId))
            );
        schedulingRequestRepository
            .Setup(x => x.ListAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, CancellationToken _) => List(Of<SchedulingRequest>().Where(x => x.SchoolId == schoolId))
            );
        schedulingRequestRepository
            .Setup(x => x.ListReadyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, CancellationToken _) =>
                    List(Of<SchedulingRequest>().Where(x => x.SchoolId == schoolId && x.Status == RequestStatus.Ready))
            );
        schedulingRequestRepository
            .Setup(x => x.ListEnrollmentsAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid requestId, int revision, CancellationToken _) =>
                    List(
                        Of<SchedulingRequestEnrollment>()
                            .Where(x => x.RequestId == requestId && x.RequestRevision == revision)
                    )
            );
        schedulingRequestRepository
            .Setup(x => x.ListGroupsAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid requestId, int revision, CancellationToken _) =>
                    List(
                        Of<SchedulingRequestGroup>()
                            .Where(x => x.RequestId == requestId && x.RequestRevision == revision)
                    )
            );
        schedulingRequestRepository
            .Setup(x => x.Add(It.IsAny<SchedulingRequest>()))
            .Callback((SchedulingRequest row) => Current.Add(row));
        schedulingRequestRepository
            .Setup(x => x.AddEnrollment(It.IsAny<SchedulingRequestEnrollment>()))
            .Callback((SchedulingRequestEnrollment row) => Current.Add(row));
        schedulingRequestRepository
            .Setup(x => x.AddGroup(It.IsAny<SchedulingRequestGroup>()))
            .Callback((SchedulingRequestGroup row) => Current.Add(row));
        schedulingRequestRepository
            .Setup(x => x.AddWindow(It.IsAny<SchedulingRequestWindow>()))
            .Callback((SchedulingRequestWindow row) => Current.Add(row));
        schedulingRequestRepository
            .Setup(x => x.AddResource(It.IsAny<SchedulingRequestResource>()))
            .Callback((SchedulingRequestResource row) => Current.Add(row));
        schedulingRequestRepository
            .Setup(x => x.AddRule(It.IsAny<SchedulingRequestRule>()))
            .Callback((SchedulingRequestRule row) => Current.Add(row));
    }

    private void SetUpCandidateLessonRepository()
    {
        candidateLessonRepository
            .Setup(x => x.ListAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid requestId, int revision, CancellationToken _) =>
                    List(Of<CandidateLesson>().Where(x => x.RequestId == requestId && x.RequestRevision == revision))
            );
        candidateLessonRepository
            .Setup(x => x.ListParticipantsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid candidateLessonId, CancellationToken _) =>
                    List(Of<CandidateLessonParticipant>().Where(x => x.CandidateLessonId == candidateLessonId))
            );
        candidateLessonRepository
            .Setup(x => x.Add(It.IsAny<CandidateLesson>()))
            .Callback((CandidateLesson row) => Current.Add(row));
        candidateLessonRepository
            .Setup(x => x.AddParticipant(It.IsAny<CandidateLessonParticipant>()))
            .Callback((CandidateLessonParticipant row) => Current.Add(row));
        candidateLessonRepository
            .Setup(x => x.AddSeries(It.IsAny<RecurringLessonSeries>()))
            .Callback((RecurringLessonSeries row) => Current.Add(row));
    }

    private void SetUpSchedulingRuleVersionRepository()
    {
        schedulingRuleVersionRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid ruleVersionId, CancellationToken _) =>
                    One(Of<SchedulingRuleVersion>().Where(x => x.SchoolId == schoolId && x.Id == ruleVersionId))
            );
        schedulingRuleVersionRepository
            .Setup(x => x.ListApplicableAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, CancellationToken _) =>
                    List(Of<SchedulingRuleVersion>().Where(x => x.SchoolId == schoolId || x.SchoolId == null))
            );
        schedulingRuleVersionRepository
            .Setup(x => x.ListApplicableAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid ruleId, CancellationToken _) =>
                    List(
                        Of<SchedulingRuleVersion>()
                            .Where(x => (x.SchoolId == schoolId || x.SchoolId == null) && x.RuleId == ruleId)
                    )
            );
        schedulingRuleVersionRepository
            .Setup(x => x.ListRevisionsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid ruleId, CancellationToken _) => List(Of<SchedulingRuleVersion>().Where(x => x.RuleId == ruleId))
            );
        schedulingRuleVersionRepository
            .Setup(x => x.Add(It.IsAny<SchedulingRuleVersion>()))
            .Callback((SchedulingRuleVersion row) => Current.Add(row));
    }

    private void SetUpVehicleBlockRepository()
    {
        vehicleBlockRepository
            .Setup(x =>
                x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())
            )
            .Returns(
                (Guid schoolId, Guid blockId, Guid operationId, CancellationToken _) =>
                    One(
                        Of<VehicleBlock>()
                            .Where(x => x.Id == blockId && x.SchoolId == schoolId && x.OperationId == operationId)
                    )
            );
        vehicleBlockRepository
            .Setup(x => x.HasActiveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid vehicleId, CancellationToken _) =>
                    Task.FromResult(Of<VehicleBlock>().Any(x => x.VehicleId == vehicleId && x.Status == "Active"))
            );
        vehicleBlockRepository
            .Setup(x => x.LockVehicleAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Guid _, Guid _, CancellationToken _) => Task.FromResult(true));
        vehicleBlockRepository
            .Setup(x => x.Add(It.IsAny<VehicleBlock>()))
            .Callback((VehicleBlock row) => Current.Add(row));
    }

    private void SetUpGateCommandRepository()
    {
        gateCommandRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Guid operationId, CancellationToken _) => One(Of<GateCommand>().Where(x => x.Id == operationId)));
        gateCommandRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid operationId, CancellationToken _) =>
                    One(Of<GateCommand>().Where(x => x.SchoolId == schoolId && x.Id == operationId))
            );
        gateCommandRepository
            .Setup(x => x.Add(It.IsAny<GateCommand>()))
            .Callback((GateCommand row) => Current.Add(row));
    }

    private void SetUpSchoolTransitionRepository()
    {
        schoolTransitionRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid operationId, CancellationToken _) => One(Of<SchoolTransition>().Where(x => x.Id == operationId))
            );
        schoolTransitionRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid operationId, CancellationToken _) =>
                    One(Of<SchoolTransition>().Where(x => x.SchoolId == schoolId && x.Id == operationId))
            );
        schoolTransitionRepository
            .Setup(x => x.FindBarrierAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, CancellationToken _) => One(Of<SchoolBarrier>().Where(x => x.SchoolId == schoolId))
            );
        schoolTransitionRepository
            .Setup(x => x.Add(It.IsAny<SchoolTransition>()))
            .Callback((SchoolTransition row) => Current.Add(row));
        schoolTransitionRepository
            .Setup(x => x.AddBarrier(It.IsAny<SchoolBarrier>()))
            .Callback((SchoolBarrier row) => Current.Add(row));
    }

    private void SetUpLessonReviewRepository()
    {
        lessonReviewRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, Guid reviewId, CancellationToken _) =>
                    One(Of<LessonReview>().Where(x => x.Id == reviewId && x.SchoolId == schoolId))
            );
        lessonReviewRepository
            .Setup(x => x.ListAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid schoolId, bool includeResolved, CancellationToken _) =>
                    List(
                        Of<LessonReview>()
                            .Where(x => x.SchoolId == schoolId && (includeResolved || x.ResolvedAt == null))
                    )
            );
        lessonReviewRepository
            .Setup(x => x.ListBySourceEventAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid sourceEventId, CancellationToken _) =>
                    List(Of<LessonReview>().Where(x => x.SourceEventId == sourceEventId))
            );
        lessonReviewRepository
            .Setup(x => x.Add(It.IsAny<LessonReview>()))
            .Callback((LessonReview row) => Current.Add(row));
    }

    private void SetUpIntegrationInboxRepository()
    {
        integrationInboxRepository
            .Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(
                (Guid eventId, CancellationToken _) => One(Of<IntegrationInbox>().Where(x => x.EventId == eventId))
            );
        integrationInboxRepository
            .Setup(x => x.Add(It.IsAny<IntegrationInbox>()))
            .Callback((IntegrationInbox row) => Current.Add(row));
    }

    private void SetUpOutboxMessageRepository()
    {
        outboxMessageRepository
            .Setup(x => x.Add(It.IsAny<OutboxMessage>()))
            .Callback((OutboxMessage row) => Current.Add(row));
    }
}
