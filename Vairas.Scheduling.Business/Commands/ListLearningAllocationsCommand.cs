namespace Vairas.Scheduling.Business.Commands;

/// <summary>Bounded curriculum allocation query for the authorized Learning workload.</summary>
public sealed record ListLearningAllocationsCommand(Guid SchoolId, Guid[] EnrollmentIds, Guid[] GroupIds);
