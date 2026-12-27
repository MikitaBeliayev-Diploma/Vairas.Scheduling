namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>The request itself is wrong: a missing or malformed value, a period out of bounds.</summary>
public sealed class BadRequestException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
