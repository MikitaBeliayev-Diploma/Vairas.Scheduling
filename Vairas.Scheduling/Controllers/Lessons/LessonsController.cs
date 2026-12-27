namespace Vairas.Scheduling.Controllers.Lessons;

[Authorize(Policy = AuthorizationPolicies.SchedulingEntry)]
public sealed class LessonsController(
    ILessonService lessonService,
    ISchedulingOperationService operationService,
    IAvailabilityService availabilityService,
    ISchedulingActorFactory actors
) : VairasApiBaseController
{
    /// <summary>Atomically reserve a practical lesson and all its resources.</summary>
    [HttpPost("api/v1/practical-lessons", Name = "createPracticalLesson")]
    [ProducesResponseType<LessonResponse>(201)]
    public async Task<ActionResult<LessonResponse>> Practical(
        CreateLessonRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        var result = (
            await lessonService.CreateAsync(
                request.ToCommand(),
                LessonKind.Practical,
                operation,
                await actors.CreateAsync(HttpContext, ct),
                ct
            )
        ).ToResponse();
        return Created($"/api/v1/practical-lessons/{result.LessonId}?schoolId={result.SchoolId}", result);
    }

    /// <summary>Reserve a theory group, teacher and the exact participant roster.</summary>
    [HttpPost("api/v1/theory-lessons", Name = "createTheoryLesson")]
    [ProducesResponseType<LessonResponse>(201)]
    public async Task<ActionResult<LessonResponse>> Theory(
        CreateLessonRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        var result = (
            await lessonService.CreateAsync(
                request.ToCommand(),
                LessonKind.Theory,
                operation,
                await actors.CreateAsync(HttpContext, ct),
                ct
            )
        ).ToResponse();
        return Created($"/api/v1/theory-lessons/{result.LessonId}?schoolId={result.SchoolId}", result);
    }

    /// <summary>Read an authorized practical or theory lesson.</summary>
    [
        HttpGet("api/v1/practical-lessons/{lessonId:guid}", Name = "getPracticalLesson"),
        HttpGet("api/v1/theory-lessons/{lessonId:guid}", Name = "getTheoryLesson")
    ]
    public async Task<ActionResult<LessonResponse>> Get(Guid lessonId, [FromQuery] Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await lessonService.GetAsync(schoolId, lessonId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Replace the slot atomically; conflicts retain the original allocation.</summary>
    [
        HttpPost("api/v1/practical-lessons/{lessonId:guid}/rescheduling", Name = "reschedulePracticalLesson"),
        HttpPost("api/v1/theory-lessons/{lessonId:guid}/rescheduling", Name = "rescheduleTheoryLesson")
    ]
    public async Task<ActionResult<LessonResponse>> Reschedule(
        Guid lessonId,
        [FromQuery] Guid schoolId,
        RescheduleLessonRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await lessonService.RescheduleAsync(
                    schoolId,
                    lessonId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Cancel a scheduled lesson and release reservations with retained history.</summary>
    [
        HttpPost("api/v1/practical-lessons/{lessonId:guid}/cancellation", Name = "cancelPracticalLesson"),
        HttpPost("api/v1/theory-lessons/{lessonId:guid}/cancellation", Name = "cancelTheoryLesson")
    ]
    public async Task<ActionResult<LessonResponse>> Cancel(
        Guid lessonId,
        [FromQuery] Guid schoolId,
        CancelLessonRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await lessonService.CancelAsync(
                    schoolId,
                    lessonId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Assigned teacher records physical completion, without awarding learning credit.</summary>
    [
        HttpPost("api/v1/practical-lessons/{lessonId:guid}/completion", Name = "completePracticalLesson"),
        HttpPost("api/v1/theory-lessons/{lessonId:guid}/completion", Name = "completeTheoryLesson")
    ]
    public async Task<ActionResult<LessonResponse>> Complete(
        Guid lessonId,
        [FromQuery] Guid schoolId,
        CompleteLessonRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await lessonService.CompleteAsync(
                    schoolId,
                    lessonId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>Read the earlier states of a lesson: what it was before each move, cancellation, completion or correction.</summary>
    [HttpGet("api/v1/lessons/{lessonId:guid}/changes", Name = "getLessonChanges")]
    public async Task<ActionResult<IReadOnlyList<LessonChangeResponse>>> Changes(
        Guid lessonId,
        [FromQuery] Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await lessonService.ListChangesAsync(schoolId, lessonId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Correct a completed physical interval with explicit School correction authority and reason.</summary>
    [HttpPatch("api/v1/lessons/{lessonId:guid}/actual-interval", Name = "correctLessonActualInterval")]
    public async Task<ActionResult<LessonResponse>> Correct(
        Guid lessonId,
        [FromQuery] Guid schoolId,
        CorrectIntervalRequest request,
        [FromHeader(Name = ApiConstants.IdempotencyKeyHeader)] Guid operation,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await lessonService.CorrectAsync(
                    schoolId,
                    lessonId,
                    request.ToCommand(),
                    operation,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }

    /// <summary>List the authenticated student's or assigned teacher's own lessons; with scope "school" an administrator lists every lesson of the School.</summary>
    [HttpGet("api/v1/users/me/lessons", Name = "getMyLessons")]
    public async Task<ActionResult<IReadOnlyList<LessonResponse>>> Mine(
        Guid schoolId,
        DateTimeOffset from,
        DateTimeOffset to,
        string? scope,
        CancellationToken ct
    )
    {
        var actor = await actors.CreateAsync(HttpContext, ct);
        return scope switch
        {
            null or "mine" => Ok((await lessonService.ListMineAsync(schoolId, from, to, actor, ct)).ToResponse()),
            "school" => Ok((await lessonService.ListOfSchoolAsync(schoolId, from, to, actor, ct)).ToResponse()),
            _ => throw new BadRequestException(FailureReasons.ValidationFailed),
        };
    }

    /// <summary>List every lesson of the School in a bounded window. Administrators only.</summary>
    [HttpGet("api/v1/schools/{schoolId:guid}/lessons", Name = "listSchoolLessons")]
    public async Task<ActionResult<IReadOnlyList<LessonResponse>>> School(
        Guid schoolId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await lessonService.ListOfSchoolAsync(schoolId, from, to, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Reconcile an ambiguous command using the same operation identity.</summary>
    [HttpGet("api/v1/scheduling-operations/{operationId:guid}", Name = "getSchedulingOperation")]
    public async Task<ActionResult<OperationResponse>> Operation(Guid operationId, Guid schoolId, CancellationToken ct)
    {
        return Ok(
            (
                await operationService.GetAsync(schoolId, operationId, await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Find bounded provisional slots without exposing foreign calendars.</summary>
    [HttpGet("api/v1/schools/{schoolId:guid}/availability", Name = AvailabilityAudit.RouteName)]
    public async Task<ActionResult<AvailabilityResponse>> Availability(
        Guid schoolId,
        Guid branchId,
        Guid teacherId,
        string category,
        DateTimeOffset from,
        DateTimeOffset to,
        int durationMinutes,
        Guid? enrollmentId,
        Guid? studentId,
        Guid? vehicleId,
        Guid? groupId,
        CancellationToken ct
    )
    {
        if (durationMinutes is < 1 or > 1440)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        return Ok(
            (
                await availabilityService.GetAsync(
                    new(
                        schoolId,
                        branchId,
                        teacherId,
                        category,
                        from,
                        from.AddMinutes(durationMinutes),
                        enrollmentId,
                        studentId,
                        vehicleId,
                        groupId
                    ),
                    from,
                    to,
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }
}
