namespace Vairas.Scheduling.Business.Events;

public static class SchedulingEvents
{
    public static OutboxMessage Create(
        Lesson lesson,
        string type,
        DateTimeOffset now,
        DateTimeOffset? previousStart = null,
        DateTimeOffset? previousEnd = null
    )
    {
        var data = new Dictionary<string, object?>
        {
            ["schoolId"] = lesson.SchoolId,
            ["lessonId"] = lesson.Id,
            ["lessonKind"] = lesson.Kind.ToString(),
            ["teacherId"] = lesson.TeacherId,
        };
        if (lesson.EnrollmentId is Guid enrollment)
        {
            data["enrollmentId"] = enrollment;
        }

        if (lesson.GroupId is Guid group)
        {
            data["groupId"] = group;
        }

        if (lesson.VehicleId is Guid vehicle)
        {
            data["vehicleId"] = vehicle;
        }

        if (type == SchedulingEventTypes.LessonCancelled)
        {
            data["cancelledAt"] = now;
        }
        else if (type == SchedulingEventTypes.LessonParticipantsChanged)
        {
            data["groupMembershipRevision"] = lesson.GroupMembershipRevision;
        }
        else
        {
            data["startsAt"] = lesson.StartsAt;
            data["endsAt"] = lesson.EndsAt;
            if (type == SchedulingEventTypes.LessonCompleted)
            {
                data["scheduledDurationMinutes"] = (int)(lesson.EndsAt - lesson.StartsAt).TotalMinutes;
            }

            if (type == SchedulingEventTypes.LessonRescheduled)
            {
                data["previousStartsAt"] = previousStart
                    ?? throw new ArgumentException("Previous interval is required.");
                data["previousEndsAt"] = previousEnd ?? throw new ArgumentException("Previous interval is required.");
            }
        }
        return new()
        {
            Id = Guid.NewGuid(),
            SchoolId = lesson.SchoolId,
            AggregateId = lesson.Id,
            AggregateVersion = lesson.Revision,
            EventType = type,
            OccurredAt = now,
            AvailableAt = now,
            Payload = Wire.Save(data),
            CorrelationId = CorrelationScope.Current,
            TraceParent = System.Diagnostics.Activity.Current?.Id,
        };
    }
}
