using System.Diagnostics;

namespace Vairas.Scheduling.Business.Models;

internal sealed record PlanningBasis(LearningPlan Plan, SchoolSnapshot[] Snapshots, Guid[] CatalogueRuleIds);
