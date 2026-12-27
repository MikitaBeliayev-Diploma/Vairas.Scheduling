namespace Vairas.Scheduling.Integrations;

public sealed class VehicleManagementClient(
    IDependencyClient dependencies,
    IOptions<DependencyOptions> settings,
    TimeProvider clock
) : IVehicleManagementClient
{
    private readonly DependencyOptions options = settings.Value;

    public Task<VehicleSnapshot> VehicleAsync(CreateLessonCommand request, CancellationToken ct)
    {
        return dependencies.SendAsync<VehicleSnapshot>(
            ProviderOrigin.Require(options.VehicleBaseUrl),
            string.Format(
                IntegrationConstants.VehicleEligibilityPathFormat,
                request.VehicleId,
                request.SchoolId,
                request.BranchId,
                request.TeacherId,
                Uri.EscapeDataString(request.Category)
            ),
            null,
            null,
            ct
        );
    }

    public async Task RequireOwnershipAsync(Guid school, Guid vehicle, CancellationToken ct)
    {
        var proof = await dependencies.SendAsync<VehicleOwnershipResponse>(
            ProviderOrigin.Require(options.VehicleBaseUrl),
            string.Format(IntegrationConstants.VehicleOwnershipPathFormat, vehicle, school),
            null,
            null,
            ct
        );
        if (
            proof.SchoolId != school
            || proof.VehicleId != vehicle
            || proof.Revision < 1
            || !proof.GateSupported
            || proof.ValidUntil <= clock.GetUtcNow()
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidVehicleOwnership);
        }
    }

    public async Task ConfirmRuleScopeAsync(
        PublishSchedulingRuleCommand request,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var result = await dependencies.SendAsync<RuleScopeResponse>(
            ProviderOrigin.Require(options.VehicleBaseUrl),
            string.Format(IntegrationConstants.VehicleRuleScopePathFormat, request.ScopeResourceId),
            new
            {
                request.SchoolId,
                actorUserId = actor.UserId,
                request.ScopeKind,
                request.ScopeResourceId,
            },
            null,
            ct
        );
        if (!result.Confirms(request, actor))
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
    }
}
