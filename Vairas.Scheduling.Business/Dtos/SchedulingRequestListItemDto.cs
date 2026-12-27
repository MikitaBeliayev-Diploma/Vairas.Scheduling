namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Discoverable latest school request revision and retained planning inputs.</summary>
public sealed record SchedulingRequestListItemDto(
    SchedulingRequestDto Request,
    SchedulingRequestInputs Inputs,
    DateTimeOffset CreatedAt,
    DateTimeOffset ModifiedAt,
    bool HasProposal
);
