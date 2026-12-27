namespace Vairas.Scheduling.Business.Services;

public sealed class NotificationSourceService(IUnitOfWork unitOfWork, ILessonRepository lessonRepository)
    : INotificationSourceService
{
    public async Task<NotificationSourceResponse> ReadAsync(Guid school, Guid lesson, CancellationToken ct)
    {
        SchedulingRules.Id(school);
        SchedulingRules.Id(lesson);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var row = await lessonRepository.FindAsync(school, lesson, ct)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        var enrollments =
            row.Kind == LessonKind.Practical
                ? new[] { row.EnrollmentId!.Value }
                : (await lessonRepository.ListActiveParticipantsAsync(lesson, ct))
                    .Select(x => x.EnrollmentId)
                    .Distinct()
                    .Order()
                    .ToArray();
        return new(
            school,
            lesson,
            row.Revision,
            "Lesson",
            row.Status.ToString(),
            row.StartsAt,
            row.EndsAt,
            enrollments,
            row.TeacherId,
            null,
            null
        );
    }
}
