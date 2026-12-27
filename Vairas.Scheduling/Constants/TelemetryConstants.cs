namespace Vairas.Scheduling.Constants;

/// <summary>Names under which the service reports traces and metrics.</summary>
public static class TelemetryConstants
{
    public const string ServiceName = "Vairas.Scheduling";
    public const string OutboxMeterName = "Vairas.Scheduling.Outbox";
    public const string ServiceBusSource = "Azure.Messaging.ServiceBus.*";

    public const string OutboxPublishedCounter = "outbox_published_total";
    public const string OutboxFailuresCounter = "outbox_failures_total";
    public const string OutboxPendingGauge = "outbox_pending_count";
    public const string OutboxOldestAgeGauge = "outbox_oldest_age_seconds";
}
