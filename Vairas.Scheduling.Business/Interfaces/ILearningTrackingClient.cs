namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>What Scheduling asks Learning Tracking, the owner of training programmes and progress.</summary>
public interface ILearningTrackingClient
{
    /// <summary>What still has to be taught to the learners a scheduling request names.</summary>
    Task<LearningPlan> PlanAsync(SchedulingRequestInputs inputs, SchedulingActor actor, CancellationToken ct);

    /// <summary>Whether the learner is ready for the assessment that is being appointed.</summary>
    Task<AssessmentEvidence> AssessmentAsync(
        CreateAssessmentAppointmentCommand request,
        SchedulingActor actor,
        CancellationToken ct
    );

    /// <summary>Whether an additional lesson of this kind addresses an outstanding requirement of the enrollment.</summary>
    Task<TrainingRequirementEvidence> RequirementAsync(
        Guid school,
        Guid enrollment,
        LessonKind kind,
        SchedulingActor actor,
        CancellationToken ct
    );
}
