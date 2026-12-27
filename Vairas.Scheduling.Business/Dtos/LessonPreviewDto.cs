using System.Security.Cryptography;
using System.Text.Json;

namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Exact advisory owner basis. No lesson, operation, claim or event is written.</summary>
public sealed record LessonPreviewDto(
    string PreviewVersion,
    string Kind,
    JsonElement Arguments,
    JsonElement SourceRevisions,
    JsonElement Display
);
