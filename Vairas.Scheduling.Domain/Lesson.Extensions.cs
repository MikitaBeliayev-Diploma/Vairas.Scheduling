namespace Vairas.Scheduling.Domain;

/// <summary>Immutable reason an additional practical lesson was scheduled for its enrollment (US-010).</summary>
public sealed partial class Lesson
{
    public string? Reason { get; set; }
}
