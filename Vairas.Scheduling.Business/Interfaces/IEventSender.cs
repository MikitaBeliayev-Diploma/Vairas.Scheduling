namespace Vairas.Scheduling.Business.Interfaces;

public interface IEventSender
{
    Task SendAsync(OutboxMessage message, CancellationToken ct);
}
