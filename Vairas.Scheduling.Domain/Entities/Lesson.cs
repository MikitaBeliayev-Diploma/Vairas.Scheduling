// EF Core / Npgsql 9+ persistence model generated from Database/Vairas_Scheduling_FINAL.dbml.
// Types in other bounded contexts remain logical IDs only.
namespace Vairas.Scheduling.Domain.Entities;

public sealed class Lesson
{
    public required Guid Id { get; set; }
    public required Guid SchoolId { get; set; }
    public LessonKind Kind { get; set; }
    public required Guid BranchId { get; set; }
    public required Guid TeacherId { get; set; }
    public Guid? EnrollmentId { get; set; }
    public Guid? StudentId { get; set; }
    public Guid? VehicleId { get; set; }
    public Guid? GroupId { get; set; }
    public long? GroupMembershipRevision { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTimeOffset? ActualStart { get; set; }
    public DateTimeOffset? ActualEnd { get; set; }
    public LessonStatus Status { get; set; }
    public int Revision { get; set; }
    public Guid? SeriesId { get; set; }
    public Guid? SourceCandidateId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string CategoryCode { get; set; } = null!;
    public string? Reason { get; set; }

    /// <summary>
    /// Begins a material change of the lesson: returns the record of how the lesson was before it and advances the
    /// revision once. The caller stores the record, applies the change, updates the reservations and the
    /// participants and commits all of it in one transaction. The revision is a concurrency token, so a competing
    /// transaction that changed the lesson after it was read here fails when it is saved.
    /// </summary>
    public LessonChange BeginMaterialChange(int expectedRevision, Guid operationId, DateTimeOffset now)
    {
        if (expectedRevision <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(expectedRevision));
        }

        if (operationId == Guid.Empty)
        {
            throw new ArgumentException("Operation id is required", nameof(operationId));
        }

        if (Revision != expectedRevision)
        {
            throw new InvalidOperationException("Stale lesson revision; reload the lesson before changing it.");
        }

        var history = new LessonChange
        {
            Id = Guid.NewGuid(),
            SchoolId = SchoolId,
            LessonId = Id,
            OperationId = operationId,
            Revision = checked(Revision + 1),
            PreviousStatus = Status,
            PreviousActualStart = ActualStart,
            PreviousActualEnd = ActualEnd,
            PreviousStart = StartsAt,
            PreviousEnd = EndsAt,
            PreviousTeacherId = TeacherId,
            PreviousVehicleId = VehicleId,
            PreviousBranchId = BranchId,
            PreviousSeriesId = SeriesId,
            PreviousGroupMembershipRevision = GroupMembershipRevision,
            ChangedAt = now,
        };
        Revision = checked(Revision + 1);
        return history;
    }

    /// <summary>
    /// The reservations the lesson needs, one per distinct resource: the teacher, and the learner with the vehicle
    /// of a practical lesson or the group with its learners of a theory lesson. The caller stores the lesson, its
    /// participants and these claims in one transaction; the exclusion constraint of the database is the last
    /// barrier against two lessons taking one resource at the same time.
    /// </summary>
    public IReadOnlyList<ReservationClaim> ClaimResources(
        IReadOnlyCollection<LessonParticipant> participants,
        Guid operationId,
        DateTimeOffset now
    )
    {
        if (
            StartsAt >= EndsAt
            || operationId == Guid.Empty
            || (Kind == LessonKind.Theory && participants.Count == 0)
            || (Kind == LessonKind.Practical && (StudentId is null || participants.Count != 0))
        )
        {
            throw new InvalidOperationException("INVALID_CLAIM_INPUT");
        }

        var keys = new HashSet<(string Kind, Guid Key)> { (ResourceKinds.Instructor, TeacherId) };
        if (Kind == LessonKind.Practical)
        {
            keys.Add((ResourceKinds.Student, StudentId!.Value));
            keys.Add((ResourceKinds.Vehicle, VehicleId ?? throw new InvalidOperationException("VEHICLE_REQUIRED")));
        }
        else
        {
            keys.Add((ResourceKinds.Group, GroupId ?? throw new InvalidOperationException("GROUP_REQUIRED")));
            foreach (var participant in participants)
            {
                keys.Add((ResourceKinds.Student, participant.StudentId));
            }
        }

        return keys.Select(key => new ReservationClaim
            {
                Id = Guid.NewGuid(),
                SchoolId = SchoolId,
                OperationId = operationId,
                LessonId = Id,
                ResourceKind = key.Kind,
                ResourceKey = key.Key,
                StartsAt = StartsAt,
                EndsAt = EndsAt,
                Status = ReservationStatus.Active,
                CreatedAt = now,
            })
            .ToArray();
    }
}
