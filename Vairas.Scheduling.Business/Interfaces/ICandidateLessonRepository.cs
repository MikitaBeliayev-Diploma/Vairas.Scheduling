namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The lessons a generated proposal offers, before they are confirmed.</summary>
public interface ICandidateLessonRepository
{
    Task<IReadOnlyList<CandidateLesson>> ListAsync(Guid requestId, int revision, CancellationToken ct);

    Task<IReadOnlyList<CandidateLessonParticipant>> ListParticipantsAsync(Guid candidateLessonId, CancellationToken ct);

    void Add(CandidateLesson candidate);

    void AddParticipant(CandidateLessonParticipant participant);

    /// <summary>Records the recurrence the candidates of one demand were generated from.</summary>
    void AddSeries(RecurringLessonSeries series);
}
