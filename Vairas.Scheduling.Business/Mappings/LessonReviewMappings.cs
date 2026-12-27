namespace Vairas.Scheduling.Business.Mappings;

public static class LessonReviewMappings
{
    public static LessonReviewDto ToDto(this LessonReview x)
    {
        return new(
            x.Id,
            x.SchoolId,
            x.TargetKind,
            x.TargetId,
            x.ReasonCode,
            x.SubjectRole,
            x.SubjectUserId,
            x.SourceEventId,
            x.RaisedAt,
            x.ResolvedAt,
            x.ResolvedByUserId,
            x.ResolutionNote
        );
    }
}
