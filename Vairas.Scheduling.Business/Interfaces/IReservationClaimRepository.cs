namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The ledger of reserved time: one claim per teacher, vehicle, group and student of a lesson or appointment.</summary>
public interface IReservationClaimRepository
{
    /// <summary>The active claims on the vehicle that end after the moment.</summary>
    Task<IReadOnlyList<ReservationClaim>> ListActiveOfVehicleEndingAfterAsync(
        Guid vehicleId,
        DateTimeOffset moment,
        CancellationToken ct
    );

    /// <summary>The active claims of the school that end after the moment.</summary>
    Task<IReadOnlyList<ReservationClaim>> ListActiveEndingAfterAsync(
        Guid schoolId,
        DateTimeOffset moment,
        CancellationToken ct
    );

    Task<IReadOnlyList<ReservationClaim>> ListActiveOfLessonAsync(Guid lessonId, CancellationToken ct);

    /// <summary>The active claims on the students of the lesson.</summary>
    Task<IReadOnlyList<ReservationClaim>> ListActiveOfLessonStudentsAsync(Guid lessonId, CancellationToken ct);

    /// <summary>The active claims the operation made for the lesson.</summary>
    Task<IReadOnlyList<ReservationClaim>> ListActiveOfLessonByOperationAsync(
        Guid lessonId,
        Guid operationId,
        CancellationToken ct
    );

    Task<IReadOnlyList<ReservationClaim>> ListActiveOfAppointmentAsync(Guid appointmentId, CancellationToken ct);

    /// <summary>The claims the operation made for lessons, released ones included.</summary>
    Task<IReadOnlyList<ReservationClaim>> ListOfLessonsByOperationAsync(Guid operationId, CancellationToken ct);

    void Add(ReservationClaim claim);
}
