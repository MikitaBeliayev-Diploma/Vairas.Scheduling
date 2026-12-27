namespace Vairas.Scheduling.Mappings;

public static class CommonMappings
{
    public static CreateLessonCommand ToCommand(this CreateLessonRequest request)
    {
        return new CreateLessonCommand(
            request.SchoolId,
            request.BranchId,
            request.TeacherId,
            request.Category,
            request.StartsAt,
            request.EndsAt,
            request.EnrollmentId,
            request.StudentId,
            request.VehicleId,
            request.GroupId,
            request.Reason
        );
    }

    public static CreateLessonRequest ToRequest(this CreateLessonCommand command)
    {
        return new CreateLessonRequest(
            command.SchoolId,
            command.BranchId,
            command.TeacherId,
            command.Category,
            command.StartsAt,
            command.EndsAt,
            command.EnrollmentId,
            command.StudentId,
            command.VehicleId,
            command.GroupId,
            command.Reason
        );
    }

    public static RescheduleLessonCommand ToCommand(this RescheduleLessonRequest request)
    {
        return new RescheduleLessonCommand(request.ExpectedVersion, request.StartsAt, request.EndsAt, request.Reason);
    }

    public static LessonResponse ToResponse(this LessonDto dto)
    {
        return new LessonResponse(
            dto.LessonId,
            dto.SchoolId,
            dto.Kind,
            dto.Status,
            dto.Version,
            dto.StartsAt,
            dto.EndsAt,
            dto.ActualStart,
            dto.ActualEnd,
            dto.TeacherId,
            dto.EnrollmentId,
            dto.StudentId,
            dto.VehicleId,
            dto.GroupId,
            dto.GroupMembershipRevision,
            dto.Reason
        );
    }

    public static LessonResponse[] ToResponse(this IReadOnlyList<LessonDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static TimeInterval ToModel(this TimeWindow request)
    {
        return new TimeInterval(request.StartsAt, request.EndsAt);
    }

    public static TimeWindow ToResponse(this TimeInterval model)
    {
        return new TimeWindow(model.StartsAt, model.EndsAt);
    }

    public static OperationResponse ToResponse(this SchedulingOperationDto dto)
    {
        return new OperationResponse(dto.OperationId, dto.Status, dto.LessonIds, dto.Code);
    }

    public static OperationResponse[] ToResponse(this IReadOnlyList<SchedulingOperationDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
