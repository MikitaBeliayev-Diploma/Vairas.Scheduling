using Microsoft.Extensions.DependencyInjection;

namespace Vairas.Scheduling.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusiness(this IServiceCollection services)
    {
        services.AddScoped<ISchedulingAccessService, SchedulingAccessService>();
        services.AddScoped<ISchedulingOperationService, SchedulingOperationService>();
        services.AddScoped<ILessonPlacementService, LessonPlacementService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<ILessonPreviewService, LessonPreviewService>();
        services.AddScoped<IConfirmedLessonService, ConfirmedLessonService>();
        services.AddScoped<ISchedulingRequestService, SchedulingRequestService>();
        services.AddScoped<ISchedulingRuleService, SchedulingRuleService>();
        services.AddScoped<IAssessmentAppointmentService, AssessmentAppointmentService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IVehicleBlockService, VehicleBlockService>();
        services.AddScoped<ISchoolTransitionService, SchoolTransitionService>();
        services.AddScoped<ILessonReviewService, LessonReviewService>();
        services.AddScoped<ILearningIntegrationService, LearningIntegrationService>();
        services.AddScoped<INotificationSourceService, NotificationSourceService>();
        return services;
    }
}
