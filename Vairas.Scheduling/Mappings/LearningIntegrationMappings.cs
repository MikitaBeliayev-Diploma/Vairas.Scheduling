namespace Vairas.Scheduling.Mappings;

public static class LearningIntegrationMappings
{
    public static ListLearningAllocationsCommand ToCommand(this LearningAllocationsRequest request)
    {
        return new ListLearningAllocationsCommand(request.SchoolId, request.EnrollmentIds, request.GroupIds);
    }

    public static LearningAllocationsResponse ToResponse(this LearningAllocationsDto dto)
    {
        return new LearningAllocationsResponse(
            dto.SchoolId,
            dto.Revision,
            dto.Items.Select(x => x.ToResponse()).ToArray()
        );
    }

    public static LearningAllocationsResponse[] ToResponse(this IReadOnlyList<LearningAllocationsDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static LearningAllocation ToResponse(this LearningAllocationDto dto)
    {
        return new LearningAllocation(dto.LessonId, dto.Kind, dto.EnrollmentId, dto.GroupId, dto.Minutes, dto.Status);
    }

    public static LearningAllocation[] ToResponse(this IReadOnlyList<LearningAllocationDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static LearningAppointmentResponse ToResponse(this LearningAppointmentDto dto)
    {
        return new LearningAppointmentResponse(
            dto.SchoolId,
            dto.EnrollmentId,
            dto.DefinitionVersionId,
            dto.TeacherId,
            dto.Status,
            dto.StartsAt,
            dto.EndsAt
        );
    }

    public static LearningAppointmentResponse[] ToResponse(this IReadOnlyList<LearningAppointmentDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
