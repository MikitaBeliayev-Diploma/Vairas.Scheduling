using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Options;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Configuration.Options;
using Vairas.Scheduling.Domain;

namespace Vairas.Scheduling.Integrations;

public sealed class ServiceBusSender(IOptions<OutboxOptions> settings, ServiceBusClients clients) : IEventSender
{
    private readonly OutboxOptions options = settings.Value;
    private ServiceBusClient client => clients.Get(options.ConnectionString);

    public async Task SendAsync(OutboxMessage message, CancellationToken ct)
    {
        await using var sender = client.CreateSender(options.TopicName);
        var envelope = new ServiceBusMessage(BinaryData.FromString(message.Payload))
        {
            MessageId = message.Id.ToString("D"),
            Subject = message.EventType,
            CorrelationId = message.CorrelationId ?? message.Id.ToString("D"),
            ContentType = "application/json",
        };
        envelope.ApplicationProperties["eventType"] = message.EventType;
        envelope.ApplicationProperties["aggregateVersion"] = message.AggregateVersion;
        envelope.ApplicationProperties["eventId"] = message.Id.ToString("D");
        envelope.ApplicationProperties["eventVersion"] = 1;
        envelope.ApplicationProperties["occurredAt"] = message.OccurredAt.ToString("O");
        envelope.ApplicationProperties["producer"] = "scheduling";
        envelope.ApplicationProperties["correlationId"] = message.CorrelationId ?? message.Id.ToString("D");
        // Subscribers continue the trace of the operation that caused the event (W3C trace context).
        if (message.TraceParent is { Length: > 0 } trace)
        {
            envelope.ApplicationProperties["traceparent"] = trace;
            envelope.ApplicationProperties["Diagnostic-Id"] = trace;
        }
        envelope.ApplicationProperties["aggregateId"] = message.AggregateId.ToString("D");
        await sender.SendMessageAsync(envelope, ct);
    }
}
