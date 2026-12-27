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
            a.GetProperty(ActionArgumentNames.ExpectedVersion).GetInt32(),
            a.GetProperty(ActionArgumentNames.StartsAt).GetDateTimeOffset(),
            a.GetProperty(ActionArgumentNames.EndsAt).GetDateTimeOffset(),
            a.GetProperty(ActionArgumentNames.Reason).GetString()!
        );
    }
}
