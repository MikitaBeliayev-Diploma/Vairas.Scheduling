namespace Vairas.Scheduling.Business.Services;

public sealed class LearningIntegrationService(
    IUnitOfWork unitOfWork,
    ILessonRepository lessonRepository,
    IAssessmentAppointmentRepository assessmentAppointmentRepository
) : ILearningIntegrationService
{
    public async Task<LearningAllocationsResponse> AllocationsAsync(
        LearningAllocationsRequest request,
        CancellationToken ct
    )
    {
        SchedulingRules.Id(request.SchoolId);
        if (
            request.EnrollmentIds is null
            || request.GroupIds is null
            || request.EnrollmentIds.Length + request.GroupIds.Length > 200
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(request.SchoolId, false, ct);
        var lessons = await lessonRepository.ListNotCancelledAsync(
            request.SchoolId,
            request.EnrollmentIds,
            request.GroupIds,
            ct
        );
        if (lessons.Count > 5000)
        {
            throw new BadRequestException(FailureReasons.AllocationQueryLimit);
        }

        return new(
            request.SchoolId,
            lessons.Count == 0 ? 0 : lessons.Max(x => (long)x.Revision),
            lessons
                .OrderBy(x => x.Id)
                .Select(x => new LearningAllocation(
                    x.Id,
                    x.Kind,
                    x.EnrollmentId,
                    x.GroupId,
                    (int)(x.EndsAt - x.StartsAt).TotalMinutes,
                    x.Status.ToString()
                ))
                .ToArray()
        );
    }

    public async Task<LearningAppointmentResponse> AppointmentAsync(Guid school, Guid appointment, CancellationToken ct)
    {
        SchedulingRules.Id(school);
        SchedulingRules.Id(appointment);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var row = await assessmentAppointmentRepository.FindAsync(school, appointment, ct)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        return new(
            school,
            row.EnrollmentId,
            row.AssessmentDefinitionId,
            row.TeacherId,
            row.Status.ToString(),
            row.StartsAt,
            row.EndsAt
        );
    }
}
