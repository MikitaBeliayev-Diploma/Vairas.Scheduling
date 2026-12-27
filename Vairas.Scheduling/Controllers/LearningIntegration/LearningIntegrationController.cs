namespace Vairas.Scheduling.Controllers.LearningIntegration;

[Route("internal/v1/learning"), Authorize(Policy = AuthorizationPolicies.SourceRead)]
public sealed class LearningIntegrationController(ILearningIntegrationService reads) : VairasApiBaseController
{
    /// <summary>Return existing curriculum allocations without treating planned time as learning credit.</summary>
    [HttpPost("allocations", Name = "getLearningAllocations")]
    public async Task<ActionResult<LearningAllocationsResponse>> Allocations(
        LearningAllocationsRequest request,
        CancellationToken ct
    )
    {
        return Ok((await reads.AllocationsAsync(request.ToCommand(), ct)).ToResponse());
    }

    /// <summary>Return an exact retained calendar appointment and pinned definition identity.</summary>
    [HttpGet("assessment-appointments/{appointmentId:guid}", Name = "getLearningAssessmentAppointment")]
    public async Task<ActionResult<LearningAppointmentResponse>> Appointment(
        Guid appointmentId,
        Guid schoolId,
        CancellationToken ct
    )
    {
        return Ok((await reads.AppointmentAsync(schoolId, appointmentId, ct)).ToResponse());
    }
}
