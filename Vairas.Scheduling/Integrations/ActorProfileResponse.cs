namespace Vairas.Scheduling.Integrations;

/// <summary>The profile of the person a request is made for, as User Management answers it.</summary>
public sealed record ActorProfileResponse(
    Guid UserId,
    string Status,
    Guid? StudentId,
    Guid? TeacherId,
    Guid? AdministratorId
);
