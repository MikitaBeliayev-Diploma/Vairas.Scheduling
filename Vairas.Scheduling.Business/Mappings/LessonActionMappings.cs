using System.Text.Json;
using Vairas.ConfirmedActions;

namespace Vairas.Scheduling.Business.Mappings;

/// <summary>The command a confirmed action of the assistant stands for.</summary>
public static class LessonActionMappings
{
    public static CreateLessonCommand ToCreateLessonRequest(LessonAction action)
    {
        var request = Wire.Read<CreateLessonCommand>(action.Arguments.GetRawText());
        return SchedulingRules.LessonReason(request, LessonMappings.KindOf(request));
    }

    public static RescheduleLessonCommand ToRescheduleLessonRequest(LessonAction action)
    {
        var a = action.Arguments;
        return new(
            a.GetProperty("expectedVersion").GetInt32(),
            a.GetProperty("startsAt").GetDateTimeOffset(),
            a.GetProperty("endsAt").GetDateTimeOffset(),
            a.GetProperty("reason").GetString()!
        );
    }
}
