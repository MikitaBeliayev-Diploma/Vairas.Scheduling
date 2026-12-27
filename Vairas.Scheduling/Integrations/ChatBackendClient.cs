namespace Vairas.Scheduling.Integrations;

public sealed class ChatBackendClient(
    IDependencyClient dependencies,
    IOptions<DependencyOptions> settings,
    TimeProvider clock
) : IChatBackendClient
{
    private readonly DependencyOptions options = settings.Value;

    public Task<LessonAuthorization> AuthorizeActionAsync(LessonAuthorizationQuery query, CancellationToken ct)
    {
        return dependencies.SendAsync<LessonAuthorization>(
            ProviderOrigin.Require(options.ChatBaseUrl),
            IntegrationConstants.LessonAuthorizationPath,
            query,
            null,
            ct
        );
    }

    public async Task<DateTimeOffset> ConfirmAsync(
        SchedulingActor actor,
        Guid operation,
        string fingerprint,
        CancellationToken ct
    )
    {
        // Only a confirmed lesson action carries a confirmation the Chat service can vouch for.
        if (actor.ConfirmedAction is not { } action)
        {
            throw new UnprocessableEntityException(FailureReasons.ConfirmationInvalid);
        }

        var permission = await AuthorizeActionAsync(new(action), ct);
        if (
            !permission.Allowed
            || permission.ConfirmedAt is null
            || permission.ExpiresAt <= clock.GetUtcNow()
            || action.Binding.OperationId != operation
        )
        {
            throw new UnprocessableEntityException(FailureReasons.ConfirmationInvalid);
        }

        return permission.ConfirmedAt.Value;
    }
}
