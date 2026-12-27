namespace Vairas.Scheduling.Mappings;

public static class PlanningMappings
{
    public static CreateAssessmentAppointmentCommand ToCommand(this AssessmentRequest request)
    {
        return new CreateAssessmentAppointmentCommand(
            request.SchoolId,
            request.EnrollmentId,
            request.AssessmentDefinitionVersionId,
            request.ReadinessEvaluationId,
            request.TeacherId,
            request.BranchId,
            request.StartsAt,
            request.EndsAt,
            request.Reason,
            request.VehicleId
        );
    }

    public static RequestRevisionCommand ToCommand(this RevisionRequest request)
    {
        return new RequestRevisionCommand(request.ExpectedRevision);
    }

    public static PublishSchedulingRuleCommand ToCommand(this SchoolRuleRequest request)
    {
        return new PublishSchedulingRuleCommand(
            request.SchoolId,
            request.RuleType,
            request.Value,
            request.ExpectedRevision,
            request.Unit,
            request.ScopeKind,
            request.EffectiveFrom,
            request.SourceReference,
            request.RuleId,
            request.ScopeResourceId,
            request.Severity,
            request.EffectiveTo,
            request.Reason
        );
    }

    public static SchedulingRequestInputs ToModel(this DraftInputs request)
    {
        return new SchedulingRequestInputs(
            request.SchoolId,
            request.ProgramVersionId,
            request.EnrollmentIds,
            request.GroupIds,
            request.TeacherIds,
            request.VehicleIds,
            request.PlanningStart,
            request.PlanningEnd,
            request.RuleVersionIds,
            request.Windows?.Select(x => x.ToModel()).ToArray(),
            request.ExpectedRevision,
            request.Recurrences?.Select(x => x.ToModel()).ToArray()
        )
        {
            Issues = request.Issues,
        };
    }

    public static DraftInputs ToResponse(this SchedulingRequestInputs model)
    {
        return new DraftInputs(
            model.SchoolId,
            model.ProgramVersionId,
            model.EnrollmentIds,
            model.GroupIds,
            model.TeacherIds,
            model.VehicleIds,
            model.PlanningStart,
            model.PlanningEnd,
            model.RuleVersionIds,
            model.Windows?.Select(x => x.ToResponse()).ToArray(),
            model.ExpectedRevision,
            model.Recurrences?.Select(x => x.ToRequest()).ToArray()
        )
        {
            Issues = model.Issues,
        };
    }

    public static LessonRecurrence ToModel(this RecurrenceRequest request)
    {
        return new LessonRecurrence(
            request.Frequency,
            request.Interval,
            request.Weekdays,
            request.LocalStartTime,
            request.StartsOn,
            request.EndsOn,
            request.OccurrenceCount,
            request.DemandId
        );
    }

    public static RecurrenceRequest ToRequest(this LessonRecurrence model)
    {
        return new RecurrenceRequest(
            model.Frequency,
            model.Interval,
            model.Weekdays,
            model.LocalStartTime,
            model.StartsOn,
            model.EndsOn,
            model.OccurrenceCount,
            model.DemandId
        );
    }

    public static AssessmentResponse ToResponse(this AssessmentAppointmentDto dto)
    {
        return new AssessmentResponse(
            dto.AppointmentId,
            dto.SchoolId,
            dto.Status,
            dto.Version,
            dto.StartsAt,
            dto.EndsAt
        );
    }

    public static AssessmentResponse[] ToResponse(this IReadOnlyList<AssessmentAppointmentDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static AssessmentAppointmentDetail ToResponse(this AssessmentAppointmentDetailDto dto)
    {
        return new AssessmentAppointmentDetail(
            dto.AppointmentId,
            dto.SchoolId,
            dto.EnrollmentId,
            dto.AssessmentDefinitionVersionId,
            dto.ReadinessEvaluationId,
            dto.TeacherId,
            dto.Status,
            dto.Version,
            dto.StartsAt,
            dto.EndsAt
        );
    }

    public static AssessmentAppointmentDetail[] ToResponse(this IReadOnlyList<AssessmentAppointmentDetailDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static RuleResponse ToResponse(this SchedulingRuleDto dto)
    {
        return new RuleResponse(dto.RuleVersionId, dto.RuleId, dto.Revision, dto.Status);
    }

    public static RuleResponse[] ToResponse(this IReadOnlyList<SchedulingRuleDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static RuleVersionDetail ToResponse(this SchedulingRuleVersionDto dto)
    {
        return new RuleVersionDetail(
            dto.RuleVersionId,
            dto.RuleId,
            dto.Revision,
            dto.RuleType,
            dto.SourceKind,
            dto.Severity,
            dto.ScopeKind,
            dto.ScopeResourceId,
            dto.Value,
            dto.Unit,
            dto.EffectiveFrom,
            dto.EffectiveTo,
            dto.VerificationStatus,
            dto.Superseded,
            dto.EffectiveNow
        );
    }

    public static RuleVersionDetail[] ToResponse(this IReadOnlyList<SchedulingRuleVersionDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static RequestResponse ToResponse(this SchedulingRequestDto dto)
    {
        return new RequestResponse(dto.RequestId, dto.Revision, dto.SchoolId, dto.Status, dto.MissingItems);
    }

    public static RequestResponse[] ToResponse(this IReadOnlyList<SchedulingRequestDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static RequestPage ToResponse(this SchedulingRequestPageDto dto)
    {
        return new RequestPage(dto.Items.Select(x => x.ToResponse()).ToArray(), dto.NextOffset);
    }

    public static RequestPage[] ToResponse(this IReadOnlyList<SchedulingRequestPageDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static RequestListItem ToResponse(this SchedulingRequestListItemDto dto)
    {
        return new RequestListItem(
            dto.Request.ToResponse(),
            dto.Inputs.ToResponse(),
            dto.CreatedAt,
            dto.ModifiedAt,
            dto.HasProposal
        );
    }

    public static RequestListItem[] ToResponse(this IReadOnlyList<SchedulingRequestListItemDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static ProposalResponse ToResponse(this ScheduleProposalDto dto)
    {
        return new ProposalResponse(
            dto.RequestId,
            dto.Revision,
            dto.Status,
            dto.Lessons.Select(x => x.ToRequest()).ToArray(),
            dto.TheoryLessons.Select(x => x.ToRequest()).ToArray(),
            dto.Issues,
            dto.UnmetPreferences
        );
    }

    public static ProposalResponse[] ToResponse(this IReadOnlyList<ScheduleProposalDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
