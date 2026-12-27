using System.Security.Cryptography;
using System.Text.Json;
using Vairas.ConfirmedActions;

namespace Vairas.Scheduling.Business.Interfaces;

public interface ILessonPreviewService
{
    Task<LessonPreviewResponse> BookingPreviewAsync(
        CreateLessonRequest request,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonPreviewResponse> ReschedulingPreviewAsync(
        Guid school,
        Guid lesson,
        RescheduleLessonRequest request,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task VerifyConfirmedAsync(LessonAction action, SchedulingActor actor, CancellationToken ct);
}
