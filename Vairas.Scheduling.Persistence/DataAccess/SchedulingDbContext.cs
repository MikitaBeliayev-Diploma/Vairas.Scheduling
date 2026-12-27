namespace Vairas.Scheduling.Persistence.DataAccess;

public sealed class SchedulingDbContext(DbContextOptions<SchedulingDbContext> options) : DbContext(options)
{
    public DbSet<SchedulingRequest> SchedulingRequests => Set<SchedulingRequest>();
    public DbSet<SchedulingRequestEnrollment> SchedulingRequestEnrollments => Set<SchedulingRequestEnrollment>();
    public DbSet<SchedulingRequestGroup> SchedulingRequestGroups => Set<SchedulingRequestGroup>();
    public DbSet<SchedulingRequestResource> SchedulingRequestResources => Set<SchedulingRequestResource>();
    public DbSet<SchedulingRequestWindow> SchedulingRequestWindows => Set<SchedulingRequestWindow>();
    public DbSet<SchedulingRequestRule> SchedulingRequestRules => Set<SchedulingRequestRule>();
    public DbSet<SchedulingRuleVersion> SchedulingRuleVersions => Set<SchedulingRuleVersion>();
    public DbSet<CandidateLesson> CandidateLessons => Set<CandidateLesson>();
    public DbSet<CandidateLessonParticipant> CandidateLessonParticipants => Set<CandidateLessonParticipant>();
    public DbSet<RecurringLessonSeries> RecurringLessonSeries => Set<RecurringLessonSeries>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonParticipant> LessonParticipants => Set<LessonParticipant>();
    public DbSet<LessonChange> LessonChanges => Set<LessonChange>();
    public DbSet<AssessmentAppointment> AssessmentAppointments => Set<AssessmentAppointment>();
    public DbSet<ReservationClaim> ReservationClaims => Set<ReservationClaim>();
    public DbSet<SchedulingOperation> SchedulingOperations => Set<SchedulingOperation>();
    public DbSet<SchedulingOperationRule> SchedulingOperationRules => Set<SchedulingOperationRule>();
    public DbSet<VehicleGuard> VehicleGuards => Set<VehicleGuard>();
    public DbSet<VehicleBlock> VehicleBlocks => Set<VehicleBlock>();
    public DbSet<GateCommand> GateCommands => Set<GateCommand>();
    public DbSet<SchoolBarrier> SchoolBarriers => Set<SchoolBarrier>();
    public DbSet<SchoolTransition> SchoolTransitions => Set<SchoolTransition>();
    public DbSet<LessonReview> LessonReviews => Set<LessonReview>();
    public DbSet<IntegrationInbox> IntegrationInbox => Set<IntegrationInbox>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The exclusion constraints that keep reservations from overlapping need it.
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SchedulingDbContext).Assembly);
        // Every column is named after its property in snake_case, so no configuration names columns itself.
        var names = new NpgsqlSnakeCaseNameTranslator();
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(names.TranslateMemberName(property.Name));
            }
        }
    }
}
