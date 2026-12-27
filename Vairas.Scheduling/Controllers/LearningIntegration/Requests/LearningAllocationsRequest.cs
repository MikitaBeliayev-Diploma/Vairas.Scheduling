namespace Vairas.Scheduling.Controllers.LearningIntegration.Requests;

/// <summary>Bounded curriculum allocation query for the authorized Learning workload.</summary>
public sealed record LearningAllocationsRequest(Guid SchoolId, Guid[] EnrollmentIds, Guid[] GroupIds);
