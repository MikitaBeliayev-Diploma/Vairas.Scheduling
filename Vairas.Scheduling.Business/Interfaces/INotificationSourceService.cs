namespace Vairas.Scheduling.Business.Interfaces;

public interface INotificationSourceService
{
    Task<NotificationSourceResponse> ReadAsync(Guid school, Guid lesson, CancellationToken ct);
}
