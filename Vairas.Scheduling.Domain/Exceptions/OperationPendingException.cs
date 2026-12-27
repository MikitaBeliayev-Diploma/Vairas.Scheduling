namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>The command was accepted but its outcome is still being settled; the caller repeats it with the same operation identifier.</summary>
public sealed class OperationPendingException(FailureReason reason, Exception? innerException = null)
    : VairasBaseException(reason, innerException);
