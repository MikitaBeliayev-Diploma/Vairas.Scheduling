namespace Vairas.Scheduling.Business.Mappings;

public static class LessonMappings
{
    /// <summary>A practical lesson names one learner and a vehicle; a theory lesson names the group instead (US-019 covers both).</summary>
    public static LessonKind KindOf(CreateLessonCommand request)
    {
        return request.GroupId is null ? LessonKind.Practical : LessonKind.Theory;
    }

    public static Lesson ToLesson(
        CreateLessonCommand r,
        LessonKind kind,
        SchoolSnapshot snapshot,
        DateTimeOffset now,
        Guid? candidate = null
    )
    {
        return new()
        {
            Id = Guid.NewGuid(),
            SchoolId = r.SchoolId,
            Kind = kind,
            BranchId = r.BranchId,
            TeacherId = r.TeacherId,
            CategoryCode = r.Category,
            StartsAt = r.StartsAt,
            EndsAt = r.EndsAt,
            StudentId = r.StudentId,
            EnrollmentId = r.EnrollmentId,
            VehicleId = r.VehicleId,
            GroupId = r.GroupId,
            GroupMembershipRevision = snapshot.MembershipRevision,
            Revision = 1,
            Status = LessonStatus.Scheduled,
            CreatedAt = now,
            SourceCandidateId = candidate,
        };
    }

    public static Guid[] StudentIds(Lesson lesson, SchoolSnapshot snapshot)
    {
        return lesson.Kind == LessonKind.Practical
            ? [lesson.StudentId!.Value]
            : snapshot.Participants.Select(x => x.StudentId).ToArray();
    }

    public static LessonDto ToDto(this Lesson x)
    {
        return new(
            x.Id,
            x.SchoolId,
            x.Kind,
            x.Status,
            x.Revision,
            x.StartsAt,
            x.EndsAt,
            x.ActualStart,
            x.ActualEnd,
            x.TeacherId,
            x.EnrollmentId,
            x.StudentId,
            x.VehicleId,
            x.GroupId,
            x.GroupMembershipRevision,
            x.Reason
        );
    }
}
