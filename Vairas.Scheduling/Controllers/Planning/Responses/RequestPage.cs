namespace Vairas.Scheduling.Controllers.Planning.Responses;

/// <summary>A bounded page of authorized school scheduling requests.</summary>
public sealed record RequestPage(RequestListItem[] Items, int? NextOffset);
