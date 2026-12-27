namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>Scheduling requests: every revision with the enrollments, groups, resources, windows and rules it names.</summary>
public interface ISchedulingRequestRepository
{
    Task<SchedulingRequest?> FindAsync(Guid schoolId, Guid requestId, int revision, CancellationToken ct);

    /// <summary>Every revision of the request.</summary>
    Task<IReadOnlyList<SchedulingRequest>> ListRevisionsAsync(Guid schoolId, Guid requestId, CancellationToken ct);

    /// <summary>Every revision of every request of the school.</summary>
    Task<IReadOnlyList<SchedulingRequest>> ListAsync(Guid schoolId, CancellationToken ct);

    /// <summary>The revisions that have a proposal waiting to be confirmed.</summary>
    Task<IReadOnlyList<SchedulingRequest>> ListReadyAsync(Guid schoolId, CancellationToken ct);

    Task<IReadOnlyList<SchedulingRequestEnrollment>> ListEnrollmentsAsync(
        Guid requestId,
        int revision,
        CancellationToken ct
    );

    Task<IReadOnlyList<SchedulingRequestGroup>> ListGroupsAsync(Guid requestId, int revision, CancellationToken ct);

    void Add(SchedulingRequest request);

    void AddEnrollment(SchedulingRequestEnrollment enrollment);

    void AddGroup(SchedulingRequestGroup group);

    void AddWindow(SchedulingRequestWindow window);

    void AddResource(SchedulingRequestResource resource);

    void AddRule(SchedulingRequestRule rule);
}
