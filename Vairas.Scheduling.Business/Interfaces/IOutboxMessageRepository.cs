namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The events waiting to be published; they are written in the transaction of the change they describe.</summary>
public interface IOutboxMessageRepository
{
    void Add(OutboxMessage message);
}
