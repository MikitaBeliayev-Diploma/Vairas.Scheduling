namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Current immutable request revision and safe validation issues.</summary>
public sealed record SchedulingRequestDto(
    Guid RequestId,
    int Revision,
    Guid SchoolId,
    RequestStatus Status,
    IReadOnlyList<string> MissingItems
);
