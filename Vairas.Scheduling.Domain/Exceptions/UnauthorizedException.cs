namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>The caller is not identified: no token, or a session that is no longer valid.</summary>
public sealed class UnauthorizedException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
