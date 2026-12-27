namespace Vairas.Scheduling.Mappings;

public static class NotificationSourceMappings
{
    public static NotificationSourceResponse ToResponse(this NotificationSourceDto dto)
    {
        return new NotificationSourceResponse(
            dto.SchoolId,
            dto.SourceId,
            dto.Revision,
            dto.Kind,
            dto.Status,
            dto.StartsAt,
            dto.EndsAt,
            dto.EnrollmentIds,
            dto.TeacherId,
            dto.AssessedAt,
            dto.Outcome
        );
    }

    public static NotificationSourceResponse[] ToResponse(this IReadOnlyList<NotificationSourceDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
