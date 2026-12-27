using Microsoft.Extensions.DependencyInjection;

namespace Vairas.Scheduling.Tests;

/// <summary>The services of the application as one request has them: all of them work on the same repositories.</summary>
internal sealed class SchedulingServices(IServiceProvider provider)
{
    public ILessonService Lessons => provider.GetRequiredService<ILessonService>();
    public ISchedulingOperationService Operations => provider.GetRequiredService<ISchedulingOperationService>();
    public ISchedulingRequestService Requests => provider.GetRequiredService<ISchedulingRequestService>();
    public ISchedulingRuleService Rules => provider.GetRequiredService<ISchedulingRuleService>();
    public IAssessmentAppointmentService Assessments => provider.GetRequiredService<IAssessmentAppointmentService>();
    public IAvailabilityService Availability => provider.GetRequiredService<IAvailabilityService>();
    public ILessonPreviewService Previews => provider.GetRequiredService<ILessonPreviewService>();
    public IConfirmedLessonService Confirmed => provider.GetRequiredService<IConfirmedLessonService>();
    public IVehicleBlockService Blocks => provider.GetRequiredService<IVehicleBlockService>();
    public ISchoolTransitionService Transitions => provider.GetRequiredService<ISchoolTransitionService>();
    public ILessonReviewService Reviews => provider.GetRequiredService<ILessonReviewService>();
}
