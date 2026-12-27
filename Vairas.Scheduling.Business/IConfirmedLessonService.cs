using System.Text.Json;
using Vairas.ConfirmedActions;

namespace Vairas.Scheduling.Business;

public interface IConfirmedLessonService
{
    Task<LessonActionReceipt> ExecuteConfirmedAsync(LessonAction action, SchedulingActor actor, CancellationToken ct);
    Task<LessonActionReceipt> ResolveConfirmedAsync(
        LessonAction action,
        CancellationToken ct,
        string rejectionCode = "NOT_EXECUTED"
    );
}
