namespace Vairas.Scheduling.Domain.Constants;

/// <summary>The kind of a session as the rule engine reads it: the name of the kind of the lesson.</summary>
public static class SessionKinds
{
    public const string Practical = nameof(LessonKind.Practical);
    public const string Theory = nameof(LessonKind.Theory);
}
