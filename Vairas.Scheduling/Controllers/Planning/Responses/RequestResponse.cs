namespace Vairas.Scheduling.Controllers.Planning.Responses;

/// <summary>Current immutable request revision and safe validation issues.</summary>
public sealed record RequestResponse(
    Guid RequestId,
    int Revision,
    Guid SchoolId,
    RequestStatus Status,
    IReadOnlyList<string> MissingItems
);
