namespace Vairas.Scheduling.Security.Actors;

public sealed class SchedulingActorFactory(
    IDependencyClient dependencies,
    IOptions<DependencyOptions> settings,
    TimeProvider clock
) : ISchedulingActorFactory
{
    private readonly DependencyOptions options = settings.Value;

    public async Task<SchedulingActor> CreateAsync(HttpContext http, CancellationToken ct)
    {
        var auth = await http.AuthenticateAsync(SecurityConstants.UserScheme);
        if (
            !auth.Succeeded
            || auth.Principal is null
            || !Guid.TryParse(auth.Principal.FindFirstValue(SecurityConstants.SubjectClaim), out var identity)
            || identity == Guid.Empty
            || !Guid.TryParse(auth.Principal.FindFirstValue(SecurityConstants.SessionIdClaim), out var sid)
            || sid == Guid.Empty
        )
        {
            throw new UnauthorizedException(FailureReasons.InvalidIdentity);
        }

        var start = clock.GetUtcNow();
        var session = await dependencies.SendAsync<SessionValidationResponse>(
            options.AuthBaseUrl,
            IntegrationConstants.SessionValidationPath,
            new { identityId = identity, sessionId = sid },
            null,
            ct
        );
        if (session.IdentityId != identity || session.SessionId != sid || session.ValidUntil <= clock.GetUtcNow())
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidSessionEvidence);
        }

        if (!session.Active)
        {
            throw new UnauthorizedException(FailureReasons.SessionInvalid);
        }

        var header = http.Request.Headers.Authorization.ToString();
        if (!header.StartsWith(SecurityConstants.BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedException(FailureReasons.AuthenticationRequired);
        }

        var profile = ReadPreviewDelegation.Marked(auth.Principal)
            ? await dependencies.SendAsync<ActorProfileResponse>(
                options.UserManagementBaseUrl,
                IntegrationConstants.AssistantActorPath,
                new { identityId = identity, sessionId = sid },
                null,
                ct
            )
            : await dependencies.SendAsync<ActorProfileResponse>(
                options.UserManagementBaseUrl,
                IntegrationConstants.SelfProfilePath,
                null,
                header[SecurityConstants.BearerPrefix.Length..],
                ct
            );
        if (profile.UserId == Guid.Empty || profile.Status != IntegrationConstants.ActiveUserStatus)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        var trusted = start.AddSeconds(IntegrationConstants.ActorTrustSeconds);
        var until = session.ValidUntil < trusted ? session.ValidUntil : trusted;
        var execution = LessonActions.IsExecution(auth.Principal);
        var executionBinding = execution ? LessonActions.Parse(auth.Principal, 2) : null;
        if (executionBinding is not null && executionBinding.UserId != profile.UserId)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        if (
            executionBinding is not null
            && long.TryParse(auth.Principal.FindFirstValue(SecurityConstants.ExpiryClaim), out var tokenExpiry)
        )
        {
            var expires = DateTimeOffset.FromUnixTimeSeconds(tokenExpiry);
            if (expires < until)
            {
                until = expires;
            }
        }
        return new(
            identity,
            profile.UserId,
            profile.StudentId,
            profile.TeacherId,
            execution ? Channels.Mcp : Channels.Web,
            execution ? Channels.McpServerWorkload : null,
            until,
            executionBinding?.PreviewId
        );
    }
}
