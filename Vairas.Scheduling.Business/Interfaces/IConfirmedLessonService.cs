namespace Vairas.Scheduling.Business.Interfaces;

public interface IConfirmedLessonService
{
    Task<LessonActionReceipt> ExecuteConfirmedAsync(LessonAction action, SchedulingActor actor, CancellationToken ct);

    Task<LessonActionReceipt> ResolveConfirmedAsync(
        LessonAction action,
        CancellationToken ct,
        string rejectionCode = OutcomeCodes.NotExecuted
    );
}
