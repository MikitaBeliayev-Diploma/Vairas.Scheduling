using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vairas.Scheduling.Business;

namespace Vairas.Scheduling.Controllers.NotificationSource;

[Route("internal/v1/notifications/lessons/{lessonId:guid}"), Authorize(Policy = "scheduling.notifications.read")]
public sealed class NotificationSourceController(INotificationSourceService service) : VairasApiBaseController
{
    /// <summary>Read the current lesson revision, state, interval and committed enrollment recipients.</summary>
    [HttpGet(Name = "getLessonNotificationSource")]
    public async Task<NotificationSourceResponse> Read(Guid lessonId, Guid schoolId, CancellationToken ct)
    {
        return (await service.ReadAsync(schoolId, lessonId, ct)).ToResponse();
    }
}
