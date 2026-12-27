namespace Vairas.Scheduling.Business.Interfaces;

public interface INotificationSourceService
{
    Task<NotificationSourceDto> ReadAsync(Guid school, Guid lesson, CancellationToken ct);
}
