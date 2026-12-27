namespace Vairas.Scheduling.Mappings;

public static class LessonsMappings
{
    public static CancelLessonCommand ToCommand(this CancelLessonRequest request)
    {
        return new CancelLessonCommand(request.ExpectedVersion, request.Reason);
    }

    public static CompleteLessonCommand ToCommand(this CompleteLessonRequest request)
    {
        return new CompleteLessonCommand(request.ExpectedVersion, request.ActualStart, request.ActualEnd);
    }

    public static CorrectLessonIntervalCommand ToCommand(this CorrectIntervalRequest request)
    {
        return new CorrectLessonIntervalCommand(
            request.ExpectedVersion,
            request.ActualStart,
            request.ActualEnd,
            request.Reason
        );
    }

    public static LessonChangeResponse ToResponse(this LessonChangeDto dto)
    {
        return new LessonChangeResponse(
            dto.Revision,
            dto.ChangedAt,
            dto.PreviousStatus,
            dto.PreviousStartsAt,
            dto.PreviousEndsAt,
            dto.PreviousTeacherId,
            dto.PreviousVehicleId,
            dto.PreviousBranchId,
            dto.PreviousActualStart,
            dto.PreviousActualEnd
        );
    }

    public static LessonChangeResponse[] ToResponse(this IReadOnlyList<LessonChangeDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static AvailabilityResponse ToResponse(this AvailabilityDto dto)
    {
        return new AvailabilityResponse(dto.SchoolId, dto.Slots.Select(x => x.ToResponse()).ToArray());
    }

    public static AvailabilityResponse[] ToResponse(this IReadOnlyList<AvailabilityDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
