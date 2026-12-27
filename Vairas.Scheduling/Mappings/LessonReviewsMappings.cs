namespace Vairas.Scheduling.Mappings;

public static class LessonReviewsMappings
{
    public static ResolveLessonReviewCommand ToCommand(this ResolveLessonReviewRequest request)
    {
        return new ResolveLessonReviewCommand(request.Note);
    }

    public static LessonReviewResponse ToResponse(this LessonReviewDto dto)
    {
        return new LessonReviewResponse(
            dto.ReviewId,
            dto.SchoolId,
            dto.TargetKind,
            dto.TargetId,
            dto.ReasonCode,
            dto.SubjectRole,
            dto.SubjectUserId,
            dto.SourceEventId,
            dto.RaisedAt,
            dto.ResolvedAt,
            dto.ResolvedByUserId,
            dto.ResolutionNote
        );
    }

    public static LessonReviewResponse[] ToResponse(this IReadOnlyList<LessonReviewDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
