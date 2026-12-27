namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// Blocks that take a vehicle out of the schedule, asked for by the service that owns vehicles.
/// </summary>
public sealed class VehicleBlockService(
    IUnitOfWork unitOfWork,
    IReservationClaimRepository reservationClaimRepository,
    IVehicleBlockRepository vehicleBlockRepository,
    IGateCommandRepository gateCommandRepository,
    IVehicleManagementClient vehicleManagementClient,
    TimeProvider clock
) : IVehicleBlockService
{
    public async Task<VehicleBlockOutcomeDto> BlockAsync(
        CreateVehicleBlockCommand r,
        string workload,
        CancellationToken ct
    )
    {
        SchedulingRules.Id(r.SchoolId);
        SchedulingRules.Id(r.OperationId);
        SchedulingRules.Id(r.VehicleId);
        if (r.Reason is not ("Maintenance" or "Deactivation") || r.ConflictPolicy != "RejectIfFutureBookings")
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var fingerprint = Wire.Hash(new { workload, r });
        await using (await unitOfWork.BeginTransactionAsync(r.SchoolId, false, ct))
        {
            var saved = await gateCommandRepository.FindAsync(r.OperationId, ct);
            if (saved is not null)
            {
                return BlockReplay(saved, fingerprint);
            }
        }
        await vehicleManagementClient.RequireOwnershipAsync(r.SchoolId, r.VehicleId, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(r.SchoolId, true, ct);
        var prior = await gateCommandRepository.FindAsync(r.OperationId, ct);
        if (prior is not null)
        {
            return BlockReplay(prior, fingerprint);
        }

        if (!await vehicleBlockRepository.LockVehicleAsync(r.SchoolId, r.VehicleId, ct))
        {
            throw new ConflictException(FailureReasons.ResourceUnavailable);
        }

        var now = clock.GetUtcNow();
        var blocked = await vehicleBlockRepository.HasActiveAsync(r.VehicleId, ct);
        var future =
            (await reservationClaimRepository.ListActiveOfVehicleEndingAfterAsync(r.VehicleId, now, ct)).Count > 0;
        var result =
            blocked || future
                ? new VehicleBlockOutcomeDto(
                    r.OperationId,
                    r.VehicleId,
                    OutcomeStatuses.Rejected,
                    now,
                    null,
                    blocked ? "VEHICLE_ALREADY_BLOCKED" : "FUTURE_LESSONS_EXIST"
                )
                : new VehicleBlockOutcomeDto(
                    r.OperationId,
                    r.VehicleId,
                    VehicleBlockStatuses.Active,
                    now,
                    Guid.NewGuid()
                );
        if (result.BlockId is Guid id)
        {
            vehicleBlockRepository.Add(
                new VehicleBlock
                {
                    Id = id,
                    SchoolId = r.SchoolId,
                    VehicleId = r.VehicleId,
                    OperationId = r.OperationId,
                    Reason = r.Reason,
                    CreatedAt = now,
                }
            );
        }

        gateCommandRepository.Add(
            new GateCommand
            {
                Id = r.OperationId,
                SchoolId = r.SchoolId,
                Kind = "Block",
                Fingerprint = fingerprint,
                ResultJson = Wire.Save(result),
                HttpStatus = result.Status == OutcomeStatuses.Rejected ? 409 : 201,
            }
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<VehicleBlockOutcomeDto> GetOutcomeAsync(Guid school, Guid operation, CancellationToken ct)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var row = await gateCommandRepository.FindAsync(school, operation, ct)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        return Wire.Read<VehicleBlockOutcomeDto>(row.ResultJson);
    }

    public async Task<VehicleBlockOutcomeDto> ReleaseAsync(
        Guid block,
        ReleaseVehicleBlockCommand r,
        string workload,
        CancellationToken ct
    )
    {
        SchedulingRules.Id(r.ReleaseOperationId);
        if (r.ReleaseOperationId == r.OperationId || r.Reason is not ("Reactivated" or "CompensateFailedTransition"))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var fingerprint = Wire.Hash(
            new
            {
                workload,
                block,
                r,
            }
        );
        await using var transaction = await unitOfWork.BeginTransactionAsync(r.SchoolId, true, ct);
        var prior = await gateCommandRepository.FindAsync(r.ReleaseOperationId, ct);
        if (prior is not null)
        {
            return BlockReplay(prior, fingerprint);
        }

        var row = await vehicleBlockRepository.FindAsync(r.SchoolId, block, r.OperationId, ct)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        if (!await vehicleBlockRepository.LockVehicleAsync(r.SchoolId, row.VehicleId, ct))
        {
            throw new ConflictException(FailureReasons.ResourceUnavailable);
        }

        row.Status = VehicleBlockStatuses.Released;
        var result = new VehicleBlockOutcomeDto(
            r.OperationId,
            row.VehicleId,
            VehicleBlockStatuses.Released,
            clock.GetUtcNow(),
            row.Id
        );
        gateCommandRepository.Add(
            new GateCommand
            {
                Id = r.ReleaseOperationId,
                SchoolId = r.SchoolId,
                Kind = "Release",
                Fingerprint = fingerprint,
                ResultJson = Wire.Save(result),
                HttpStatus = 200,
            }
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    private static VehicleBlockOutcomeDto BlockReplay(GateCommand prior, string fingerprint)
    {
        if (prior.Fingerprint != fingerprint)
        {
            throw new ConflictException(FailureReasons.CommandPayloadMismatch);
        }

        return Wire.Read<VehicleBlockOutcomeDto>(prior.ResultJson) with
        {
            Replayed = true,
        };
    }
}
