namespace Vairas.Scheduling.Mappings;

public static class InternalMappings
{
    public static CreateVehicleBlockCommand ToCommand(this CreateBlockRequest request)
    {
        return new CreateVehicleBlockCommand(
            request.SchoolId,
            request.OperationId,
            request.VehicleId,
            request.Reason,
            request.ConflictPolicy
        );
    }

    public static ReleaseVehicleBlockCommand ToCommand(this ReleaseBlockRequest request)
    {
        return new ReleaseVehicleBlockCommand(
            request.SchoolId,
            request.OperationId,
            request.ReleaseOperationId,
            request.Reason
        );
    }

    public static PrepareSchoolTransitionCommand ToCommand(this SchoolTransitionRequest request)
    {
        return new PrepareSchoolTransitionCommand(
            request.SchoolId,
            request.OperationId,
            request.ActorUserId,
            request.BeforeRevision,
            request.AfterRevision,
            request.TargetKind,
            request.TargetId,
            request.EffectiveFrom,
            request.ReducesEligibility,
            request.ResourceKind,
            request.ResourceId,
            request.Rosters.Select(x => x.ToModel()).ToArray()
        );
    }

    public static SchoolRosterChange ToModel(this RosterChange request)
    {
        return new SchoolRosterChange(
            request.LessonId,
            request.ExpectedRevision,
            request.MembershipRevision,
            request.Participants
        );
    }

    public static BlockOutcome ToResponse(this VehicleBlockOutcomeDto dto)
    {
        return new BlockOutcome(dto.OperationId, dto.VehicleId, dto.Status, dto.UpdatedAt, dto.BlockId, dto.ErrorCode);
    }

    public static BlockOutcome[] ToResponse(this IReadOnlyList<VehicleBlockOutcomeDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static TransitionOutcome ToResponse(this SchoolTransitionOutcomeDto dto)
    {
        return new TransitionOutcome(dto.OperationId, dto.SchoolId, dto.Status, dto.Revision);
    }

    public static TransitionOutcome[] ToResponse(this IReadOnlyList<SchoolTransitionOutcomeDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }

    public static TrainingSourceResponse ToResponse(this TrainingSourceDto dto)
    {
        return new TrainingSourceResponse(
            dto.LessonId,
            dto.SchoolId,
            dto.LessonRevision,
            dto.Kind,
            dto.PhysicallyCompleted,
            dto.SourceValid,
            dto.ActualStart,
            dto.ActualEnd,
            dto.GroupMembershipRevision,
            dto.TeacherId,
            dto.EnrollmentId,
            dto.StudentId,
            dto.VehicleId,
            dto.GroupId
        );
    }

    public static TrainingSourceResponse[] ToResponse(this IReadOnlyList<TrainingSourceDto> dtos)
    {
        return dtos.Select(x => x.ToResponse()).ToArray();
    }
}
