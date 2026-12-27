namespace Vairas.Scheduling.Integrations;

public sealed class UserManagementClient(IDependencyClient dependencies, IOptions<DependencyOptions> settings)
    : IUserManagementClient
{
    private readonly DependencyOptions options = settings.Value;

    public Task<UserRoleProfiles> UserProfilesAsync(Guid user, CancellationToken ct)
    {
        return dependencies.SendAsync<UserRoleProfiles>(
            options.UserManagementBaseUrl,
            string.Format(IntegrationConstants.UserRoleProfilesPathFormat, user),
            null,
            null,
            ct
        );
    }
}
