namespace Vairas.Scheduling.Business.Interfaces;

public interface IReservationAuthority
{
    Task<IReadOnlyList<Session>> ReadAsync(
        Guid school,
        IReadOnlyCollection<Guid> students,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct,
        IReadOnlyCollection<Guid>? instructors = null,
        IReadOnlyCollection<Guid>? vehicles = null
    );
}
