namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>The caller is identified but may not do this.</summary>
public sealed class ForbiddenException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
