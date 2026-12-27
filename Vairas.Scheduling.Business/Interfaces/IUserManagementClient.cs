namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>What Scheduling asks User Management, the owner of user profiles.</summary>
public interface IUserManagementClient
{
    /// <summary>The student and teacher profiles of a user, for settling the lessons of a deactivated one.</summary>
    Task<UserRoleProfiles> UserProfilesAsync(Guid user, CancellationToken ct);
}
