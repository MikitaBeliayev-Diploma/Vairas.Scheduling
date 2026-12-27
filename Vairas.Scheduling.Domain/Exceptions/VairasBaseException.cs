namespace Vairas.Scheduling.Domain.Exceptions;

/// <summary>
/// An expected refusal. The type says what kind of answer the caller gets; the reason says why. The reason stays on
/// the exception because the services that call the internal routes act on its code, a rejected operation keeps it,
/// and the web client reads it beside the code of the kind.
/// </summary>
public abstract class VairasBaseException(FailureReason reason, Exception? innerException = null)
    : Exception(reason.Message, innerException)
{
    public FailureReason Reason { get; } = reason;
}
