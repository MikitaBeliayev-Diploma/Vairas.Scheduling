namespace Vairas.Scheduling.Mappings;

public static class AssistantPreviewsMappings
{
    public static LessonPreviewResponse ToResponse(this LessonPreviewDto dto)
    {
        return new LessonPreviewResponse(dto.PreviewVersion, dto.Kind, dto.Arguments, dto.SourceRevisions, dto.Display);
    }

    public static LessonPreviewResponse[] ToResponse(this IReadOnlyList<LessonPreviewDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
