namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>Another service, or what it answered, cannot be relied on right now; the same request may succeed later.</summary>
public sealed class ServiceUnavailableException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
