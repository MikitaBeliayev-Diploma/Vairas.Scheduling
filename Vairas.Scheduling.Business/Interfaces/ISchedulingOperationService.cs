namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchedulingOperationService
{
    Task<SchedulingOperationDto> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    /// <summary>The recorded outcome of a command, when the command has run before.</summary>
    Task<(bool Found, T? Value)> FindRecordedAsync<T>(
        Guid school,
        Guid operation,
        string action,
        Guid? target,
        object payload,
        SchedulingActor actor,
        CancellationToken ct
    );

    /// <summary>
    /// Runs the work of a command in one writing transaction and records its outcome. A refusal is recorded too, so
    /// a repeat is refused the same way.
    /// </summary>
    Task<T> RunAsync<T>(
        Guid school,
        Guid operation,
        string action,
        Guid? target,
        object payload,
        SchedulingActor actor,
        SchoolSnapshot snapshot,
        Func<IUnitOfWorkTransaction, DateTimeOffset, Task<T>> work,
        CancellationToken ct
    );
}
