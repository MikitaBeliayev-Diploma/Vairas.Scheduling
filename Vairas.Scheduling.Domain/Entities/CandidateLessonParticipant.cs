// EF Core / Npgsql 9+ persistence model generated from Database/Vairas_Scheduling_FINAL.dbml.
// Types in other bounded contexts remain logical IDs only.
namespace Vairas.Scheduling.Domain.Entities;

public sealed class CandidateLessonParticipant
{
    public required Guid CandidateLessonId { get; set; }
    public required Guid EnrollmentId { get; set; }
    public required Guid StudentId { get; set; }
    public long MembershipRevision { get; set; }
}
