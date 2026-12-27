namespace Vairas.Scheduling.Domain.Constants;

/// <summary>The types of the events the service publishes. Subscribers choose by these names.</summary>
public static class SchedulingEventTypes
{
    public const string LessonScheduled = "LessonScheduled";
    public const string LessonRescheduled = "LessonRescheduled";
    public const string LessonCancelled = "LessonCancelled";
    public const string LessonCompleted = "LessonCompleted";
    public const string LessonParticipantsChanged = "LessonParticipantsChanged";
}
