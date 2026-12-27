using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business;

public interface IEventSender
{
    Task SendAsync(OutboxMessage message, CancellationToken ct);
}
