namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The bookings an administrator has to look at because a participant was deactivated.</summary>
public interface ILessonReviewRepository
{
    Task<LessonReview?> FindAsync(Guid schoolId, Guid reviewId, CancellationToken ct);

    Task<IReadOnlyList<LessonReview>> ListAsync(Guid schoolId, bool includeResolved, CancellationToken ct);

    /// <summary>
    /// The reviews one event raised. The school is not part of the question; the row-level security of the database
    /// still hides the reviews of other schools.
    /// </summary>
    Task<IReadOnlyList<LessonReview>> ListBySourceEventAsync(Guid sourceEventId, CancellationToken ct);

    void Add(LessonReview review);
}
