namespace Vairas.Scheduling.Integrations;

public sealed class SchedulingEventSender(IOptions<OutboxOptions> settings, ServiceBusClients clients) : IEventSender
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
            ContentType = IntegrationConstants.EventContentType,
        };
        envelope.ApplicationProperties[IntegrationConstants.EventTypeProperty] = message.EventType;
        envelope.ApplicationProperties[IntegrationConstants.AggregateVersionProperty] = message.AggregateVersion;
        envelope.ApplicationProperties[IntegrationConstants.EventIdProperty] = message.Id.ToString("D");
        envelope.ApplicationProperties[IntegrationConstants.EventVersionProperty] = IntegrationConstants.EventVersion;
        envelope.ApplicationProperties[IntegrationConstants.OccurredAtProperty] = message.OccurredAt.ToString("O");
        envelope.ApplicationProperties[IntegrationConstants.ProducerProperty] = IntegrationConstants.EventProducer;
        envelope.ApplicationProperties[IntegrationConstants.CorrelationIdProperty] = message.CorrelationId
            ?? message.Id.ToString("D");
        // Subscribers continue the trace of the operation that caused the event (W3C trace context).
        if (message.TraceParent is { Length: > 0 } trace)
        {
            envelope.ApplicationProperties["traceparent"] = trace;
            envelope.ApplicationProperties["Diagnostic-Id"] = trace;
        }
        envelope.ApplicationProperties[IntegrationConstants.AggregateIdProperty] = message.AggregateId.ToString("D");
        await sender.SendMessageAsync(envelope, ct);
    }
}
