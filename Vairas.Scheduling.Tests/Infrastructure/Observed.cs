namespace Vairas.Scheduling.Tests.Infrastructure;

/// <summary>One observed response; volatile values are normalized before equivalence comparison.</summary>
public sealed record Observed(int Status, int RawLength, string Body, string Headers);
