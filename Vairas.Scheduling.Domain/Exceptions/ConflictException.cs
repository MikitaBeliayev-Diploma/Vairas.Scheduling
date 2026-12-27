namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>The operation conflicts with the current state: a stale revision, a taken time, a repeated key.</summary>
public sealed class ConflictException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
