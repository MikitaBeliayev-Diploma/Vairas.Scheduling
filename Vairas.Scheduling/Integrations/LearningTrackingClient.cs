namespace Vairas.Scheduling.Integrations;

public sealed class LearningTrackingClient(IDependencyClient dependencies, IOptions<DependencyOptions> settings)
    : ILearningTrackingClient
{
    private readonly DependencyOptions options = settings.Value;

    public Task<LearningPlan> PlanAsync(SchedulingRequestInputs inputs, SchedulingActor actor, CancellationToken ct)
    {
        return dependencies.SendAsync<LearningPlan>(
            ProviderOrigin.Require(options.LearningBaseUrl),
            IntegrationConstants.PlanningInputsPath,
            new { inputs, actorUserId = actor.UserId },
            null,
            ct
        );
    }

    public Task<AssessmentEvidence> AssessmentAsync(
        CreateAssessmentAppointmentCommand request,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        return dependencies.SendAsync<AssessmentEvidence>(
            ProviderOrigin.Require(options.LearningBaseUrl),
            IntegrationConstants.AssessmentEvidencePath,
            new { request, actorUserId = actor.UserId },
            null,
            ct
        );
    }

    public Task<TrainingRequirementEvidence> RequirementAsync(
        Guid school,
        Guid enrollment,
        LessonKind kind,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        return dependencies.SendAsync<TrainingRequirementEvidence>(
            ProviderOrigin.Require(options.LearningBaseUrl),
            IntegrationConstants.TrainingRequirementPath,
            new
            {
                schoolId = school,
                enrollmentId = enrollment,
                kind = kind.ToString(),
                actorUserId = actor.UserId,
            },
            null,
            ct
        );
    }
}
