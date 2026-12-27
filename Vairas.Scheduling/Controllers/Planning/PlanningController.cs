namespace Vairas.Scheduling.Controllers.Planning;

[Authorize(Policy = AuthorizationPolicies.SchedulingEntry)]
public sealed class PlanningController(
    ISchedulingRequestService requestService,
    ISchedulingRuleService ruleService,
    IAssessmentAppointmentService assessmentAppointmentService,
    ISchedulingActorFactory actors
) : VairasApiBaseController
{
    /// <summary>List the latest authorized school scheduling requests without browser identifier tracking.</summary>
    [HttpGet("api/v1/scheduling-requests", Name = "listSchedulingRequests")]
    public async Task<ActionResult<RequestPage>> List(
        Guid schoolId,
        CancellationToken ct,
        int offset = 0,
        int limit = 20
    )
    {
        return Ok(
            (
                await requestService.ListAsync(schoolId, offset, limit, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Read an existing generated proposal without rerunning the solver.</summary>
    [HttpGet("api/v1/scheduling-requests/{requestId:guid}/proposals/{revision:int}", Name = "getScheduleProposal")]
    public async Task<ActionResult<ProposalResponse>> Proposal(
        Guid schoolId,
        Guid requestId,
        int revision,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await requestService.GetProposalAsync(
                    schoolId,
                    requestId,
                    revision,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Save an incomplete school-scoped draft without proposing or reserving lessons.</summary>
    [HttpPost("api/v1/scheduling-requests", Name = "createSchedulingDraft")]
    [ProducesResponseType<RequestResponse>(201)]
    public async Task<ActionResult<RequestResponse>> Create(
        DraftInputs request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        var value = (
            await requestService.DraftAsync(
                null,
                request.ToModel(),
                operation,
                await actors.CreateAsync(HttpContext, ct),
                ct
            )
        ).ToResponse();
        return Created($"/api/v1/scheduling-requests/{value.RequestId}?schoolId={value.SchoolId}", value);
    }

    /// <summary>Create a new editable revision and supersede any pending source proposal.</summary>
    [HttpPut("api/v1/scheduling-requests/{requestId:guid}", Name = "reviseSchedulingDraft")]
    public async Task<ActionResult<RequestResponse>> Revise(
        Guid requestId,
        DraftInputs request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await requestService.DraftAsync(
                    requestId,
                    request.ToModel(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Read the latest authorized revision with safe missing-input categories.</summary>
    [HttpGet("api/v1/scheduling-requests/{requestId:guid}", Name = "getSchedulingRequest")]
    public async Task<ActionResult<RequestResponse>> Get(Guid requestId, Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await requestService.GetAsync(schoolId, requestId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Read the persisted inputs of the latest authorized request revision without making it editable.</summary>
    [HttpGet("api/v1/scheduling-requests/{requestId:guid}/inputs", Name = "getSchedulingRequestInputs")]
    public async Task<ActionResult<DraftInputs>> Inputs(Guid requestId, Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await requestService.GetInputsAsync(schoolId, requestId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Validate authoritative inputs and freeze the exact request revision.</summary>
    [HttpPost("api/v1/scheduling-requests/{requestId:guid}/submissions", Name = "submitSchedulingRequest")]
    public async Task<ActionResult<RequestResponse>> Submit(
        Guid requestId,
        Guid schoolId,
        RevisionRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await requestService.SubmitAsync(
                    schoolId,
                    requestId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Generate an unconfirmed proposal or prove infeasibility within the bounded input space.</summary>
    [HttpPost("api/v1/scheduling-requests/{requestId:guid}/proposals", Name = "generateScheduleProposal")]
    public async Task<ActionResult<ProposalResponse>> Generate(
        Guid requestId,
        Guid schoolId,
        RevisionRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await requestService.GenerateAsync(
                    schoolId,
                    requestId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Revalidate and atomically reserve every lesson in an exact proposal.</summary>
    [HttpPost("api/v1/scheduling-requests/{requestId:guid}/confirmations", Name = "confirmScheduleProposal")]
    public async Task<ActionResult<OperationResponse>> Confirm(
        Guid requestId,
        Guid schoolId,
        RevisionRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await requestService.ConfirmAsync(
                    schoolId,
                    requestId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Publish a new immutable School rule without weakening verified law.</summary>
    [HttpPost("api/v1/schools/{schoolId:guid}/scheduling-rule-versions", Name = "createSchoolRuleVersion")]
    [ProducesResponseType<RuleResponse>(201)]
    public async Task<ActionResult<RuleResponse>> Rule(
        Guid schoolId,
        SchoolRuleRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        if (request.SchoolId != schoolId)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var value = (
            await ruleService.PublishAsync(
                request.ToCommand(),
                operation,
                await actors.CreateAsync(HttpContext, ct),
                ct
            )
        ).ToResponse();
        return Created($"/api/v1/schools/{schoolId}/scheduling-rule-versions/{value.RuleVersionId}", value);
    }

    /// <summary>List the School rule history and applicable legal baseline; effectiveOnly returns the rules in force now.</summary>
    [HttpGet("api/v1/schools/{schoolId:guid}/scheduling-rule-versions", Name = "listSchoolRuleVersions")]
    public async Task<ActionResult<RuleVersionDetail[]>> RuleVersions(
        Guid schoolId,
        Guid? ruleId,
        CancellationToken ct,
        bool effectiveOnly = false,
        int limit = 100
    )
    {
        return Ok(
            (
                await ruleService.ListVersionsAsync(
                    schoolId,
                    ruleId,
                    effectiveOnly,
                    limit,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Read the identity, revision and verification state of an authorized School rule version.</summary>
    [HttpGet(
        "api/v1/schools/{schoolId:guid}/scheduling-rule-versions/{ruleVersionId:guid}",
        Name = "getSchoolRuleVersion"
    )]
    public async Task<ActionResult<RuleResponse>> RuleVersion(Guid schoolId, Guid ruleVersionId, CancellationToken ct)
    {
        return Ok(
            (
                await ruleService.GetAsync(schoolId, ruleVersionId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Schedule an appointment from current authoritative assessment/readiness evidence.</summary>
    [HttpPost("api/v1/assessment-appointments", Name = "scheduleAssessmentAppointment")]
    [ProducesResponseType<AssessmentResponse>(201)]
    public async Task<ActionResult<AssessmentResponse>> Assessment(
        AssessmentRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        var value = (
            await assessmentAppointmentService.CreateAsync(
                request.ToCommand(),
                operation,
                await actors.CreateAsync(HttpContext, ct),
                ct
            )
        ).ToResponse();
        return Created($"/api/v1/assessment-appointments/{value.AppointmentId}?schoolId={value.SchoolId}", value);
    }

    /// <summary>List authorized enrollment assessment allocations, including repeated appointments.</summary>
    [HttpGet("api/v1/assessment-appointments", Name = "listAssessmentAppointments")]
    public async Task<ActionResult<AssessmentAppointmentDetail[]>> Assessments(
        Guid schoolId,
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await assessmentAppointmentService.ListAsync(
                    schoolId,
                    enrollmentId,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Read an authorized assessment time/resource allocation.</summary>
    [HttpGet("api/v1/assessment-appointments/{appointmentId:guid}", Name = "getAssessmentAppointment")]
    public async Task<ActionResult<AssessmentResponse>> GetAssessment(
        Guid appointmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await assessmentAppointmentService.GetAsync(
                    schoolId,
                    appointmentId,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Cancel an appointment without changing Learning readiness or results.</summary>
    [HttpPost("api/v1/assessment-appointments/{appointmentId:guid}/cancellation", Name = "cancelAssessmentAppointment")]
    public async Task<ActionResult<AssessmentResponse>> CancelAssessment(
        Guid appointmentId,
        Guid schoolId,
        CancelLessonRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await assessmentAppointmentService.CancelAsync(
                    schoolId,
                    appointmentId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }
}
