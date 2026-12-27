namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>The request is well formed, but the state does not allow the command.</summary>
public sealed class UnprocessableEntityException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
