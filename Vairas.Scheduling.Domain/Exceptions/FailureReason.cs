namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>Why an operation was refused: a code other services and stored rows rely on, and a sentence for a person.</summary>
public sealed record FailureReason(string Code, string Message);
