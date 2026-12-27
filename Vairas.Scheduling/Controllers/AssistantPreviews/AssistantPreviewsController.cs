namespace Vairas.Scheduling.Controllers.AssistantPreviews;

[Authorize(Policy = AuthorizationPolicies.SchedulingEntry)]
public sealed class AssistantPreviewsController(ILessonPreviewService previews, ISchedulingActorFactory actors)
    : VairasApiBaseController
{
    /// <summary>Validate an exact practical booking without reserving or writing facts.</summary>
    [HttpPost("api/v1/lessons/booking-previews", Name = "previewLessonBooking")]
    public async Task<ActionResult<LessonPreviewResponse>> Booking(CreateLessonRequest request, CancellationToken ct)
    {
        return Ok(
            (
                await previews.BookingPreviewAsync(request.ToCommand(), await actors.CreateAsync(HttpContext, ct), ct)
            ).ToResponse()
        );
    }

    /// <summary>Validate a move while excluding the lesson's existing reservations.</summary>
    [HttpPost("api/v1/lessons/{lessonId:guid}/rescheduling-previews", Name = "previewLessonRescheduling")]
    public async Task<ActionResult<LessonPreviewResponse>> Move(
        Guid lessonId,
        Guid schoolId,
        RescheduleLessonRequest request,
        CancellationToken ct
    )
    {
        return Ok(
            (
                await previews.ReschedulingPreviewAsync(
                    schoolId,
                    lessonId,
                    request.ToCommand(),
                    await actors.CreateAsync(HttpContext, ct),
                    ct
                )
            ).ToResponse()
        );
    }
}
