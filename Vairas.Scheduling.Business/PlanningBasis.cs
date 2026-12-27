using System.Diagnostics;

namespace Vairas.Scheduling.Business;

internal sealed record PlanningBasis(LearningPlan Plan, SchoolSnapshot[] Snapshots, Guid[] CatalogueRuleIds);
