namespace Vairas.Scheduling.Controllers.Internal;

[Route("internal/v1")]
public sealed class InternalController(
    ILessonService lessonService,
    IVehicleBlockService vehicleBlockService,
    ISchoolTransitionService transitionService
) : VairasApiBaseController
{
    /// <summary>Return one consistent physical source revision to the authorized Learning workload.</summary>
    [
        HttpGet("lessons/{lessonId:guid}/training-source", Name = "getLessonTrainingSource"),
        Authorize(Policy = AuthorizationPolicies.SourceRead)
    ]
    public async Task<ActionResult<TrainingSourceResponse>> Source(Guid lessonId, Guid schoolId, CancellationToken ct)
    {
        return Ok((await lessonService.GetTrainingSourceAsync(schoolId, lessonId, ct)).ToResponse());
    }

    /// <summary>Acquire an immediate durable vehicle booking block.</summary>
    [
        HttpPost("vehicle-blocks", Name = "createVehicleBookingBlock"),
        Authorize(Policy = AuthorizationPolicies.VehicleGate)
    ]
    [ProducesResponseType<BlockOutcome>(201), ProducesResponseType<BlockOutcome>(409)]
    public async Task<ActionResult<BlockOutcome>> Block(CreateBlockRequest request, CancellationToken ct)
    {
        var outcome = await vehicleBlockService.BlockAsync(
            request.ToCommand(),
            User.FindFirstValue(SecurityConstants.SubjectClaim)!,
            ct
        );
        var value = outcome.ToResponse();
        return value.Status == OutcomeStatuses.Rejected ? Conflict(value)
            : outcome.Replayed ? Ok(value)
            : Created(
                $"/internal/v1/vehicle-blocks/by-operation/{value.OperationId}?schoolId={request.SchoolId}",
                value
            );
    }

    /// <summary>Resolve a lost vehicle block acknowledgement.</summary>
    [
        HttpGet("vehicle-blocks/by-operation/{operationId:guid}", Name = "getVehicleBlockCommandOutcome"),
        Authorize(Policy = AuthorizationPolicies.VehicleGate)
    ]
    public async Task<ActionResult<BlockOutcome>> BlockOutcome(Guid operationId, Guid schoolId, CancellationToken ct)
    {
        return Ok((await vehicleBlockService.GetOutcomeAsync(schoolId, operationId, ct)).ToResponse());
    }

    /// <summary>Release one precisely identified block using a distinct command identity.</summary>
    [
        HttpPost("vehicle-blocks/{blockId:guid}/release", Name = "releaseVehicleBookingBlock"),
        Authorize(Policy = AuthorizationPolicies.VehicleGate)
    ]
    public async Task<ActionResult<BlockOutcome>> Release(
        Guid blockId,
        ReleaseBlockRequest request,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await vehicleBlockService.ReleaseAsync(
                    blockId,
                    request.ToCommand(),
                    User.FindFirstValue(SecurityConstants.SubjectClaim)!,
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Freeze eligibility and protect roster additions before School changes become effective.</summary>
    [
        HttpPost("school-eligibility-operations", Name = "prepareSchoolEligibility"),
        Authorize(Policy = AuthorizationPolicies.SchoolGate)
    ]
    public async Task<ActionResult<TransitionOutcome>> Prepare(SchoolTransitionRequest request, CancellationToken ct)
    {
        return Ok((await transitionService.PrepareAsync(request.ToCommand(), ct)).ToResponse());
    }

    /// <summary>Resolve School coordination by its exact immutable operation identity.</summary>
    [
        HttpGet("school-eligibility-operations/{operationId:guid}", Name = "getSchoolEligibilityOutcome"),
        Authorize(Policy = AuthorizationPolicies.SchoolGate)
    ]
    public async Task<ActionResult<TransitionOutcome>> Outcome(Guid operationId, Guid schoolId, CancellationToken ct)
    {
        return Ok((await transitionService.GetOutcomeAsync(schoolId, operationId, ct)).ToResponse());
    }

    /// <summary>Finalize only after verifying the authoritative School decision.</summary>
    [
        HttpPost("school-eligibility-operations/{operationId:guid}/{decision}", Name = "finishSchoolEligibility"),
        Authorize(Policy = AuthorizationPolicies.SchoolGate)
    ]
    public async Task<ActionResult<TransitionOutcome>> Finish(
        Guid operationId,
        string decision,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok((await transitionService.TransitionAsync(schoolId, operationId, decision, ct)).ToResponse());
    }

    /// <summary>Return only the owning school's future allocations for preparing an exact change.</summary>
    [
        HttpGet("schools/{schoolId:guid}/lesson-impacts", Name = "getSchoolLessonImpacts"),
        Authorize(Policy = AuthorizationPolicies.SchoolGate)
    ]
    public async Task<ActionResult<IReadOnlyList<LessonResponse>>> Impacts(
        Guid schoolId,
        string targetKind,
        Guid targetId,
        DateTimeOffset from,
        CancellationToken ct
    )
    {
        return Ok((await transitionService.ListImpactsAsync(schoolId, targetKind, targetId, from, ct)).ToResponse());
    }
}
