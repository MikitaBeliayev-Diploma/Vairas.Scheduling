namespace Vairas.Scheduling.Business.Models;

/// <summary>Exact programme requirements for the submitted School/input basis.</summary>
public sealed record LearningPlan(
    Guid SchoolId,
    Guid ProgramVersionId,
    string Version,
    bool Complete,
    PlanningDemand[] Demands
);
