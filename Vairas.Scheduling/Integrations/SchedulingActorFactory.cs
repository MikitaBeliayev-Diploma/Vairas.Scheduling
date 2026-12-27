using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Configuration.Options;

namespace Vairas.Scheduling.Integrations;

public sealed class SchedulingActorFactory(
    IDependencyTransport transport,
    IOptions<DependencyOptions> settings,
    TimeProvider clock
) : ISchedulingActorFactory
{
    private readonly DependencyOptions options = settings.Value;

    public async Task<SchedulingActor> CreateAsync(HttpContext http, CancellationToken ct)
    {
        var auth = await http.AuthenticateAsync("User");
        if (
            !auth.Succeeded
            || auth.Principal is null
            || !Guid.TryParse(auth.Principal.FindFirstValue("sub"), out var identity)
            || identity == Guid.Empty
            || !Guid.TryParse(auth.Principal.FindFirstValue("sid"), out var sid)
            || sid == Guid.Empty
        )
        {
            throw new UnauthorizedException(FailureReasons.InvalidIdentity);
        }

        var start = clock.GetUtcNow();
        var session = await transport.SendAsync<UserSession>(
            options.AuthBaseUrl,
            "internal/v1/sessions/validate",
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
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedException(FailureReasons.AuthenticationRequired);
        }

        var profile = Vairas.Delegation.ReadPreviewDelegation.Marked(auth.Principal)
            ? await transport.SendAsync<Profile>(
                options.UserManagementBaseUrl,
                "internal/v1/profiles/assistant-actor",
                new { identityId = identity, sessionId = sid },
                null,
                ct
            )
            : await transport.SendAsync<Profile>(
                options.UserManagementBaseUrl,
                "api/v1/users/me",
                null,
                header[7..],
                ct
            );
        if (profile.UserId == Guid.Empty || profile.Status != "Active")
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        var until = session.ValidUntil < start.AddSeconds(30) ? session.ValidUntil : start.AddSeconds(30);
        var execution = Vairas.ConfirmedActions.LessonActions.IsExecution(auth.Principal);
        var executionBinding = execution ? Vairas.ConfirmedActions.LessonActions.Parse(auth.Principal, 2) : null;
        if (executionBinding is not null && executionBinding.UserId != profile.UserId)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        if (executionBinding is not null && long.TryParse(auth.Principal.FindFirstValue("exp"), out var tokenExpiry))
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
            execution ? "MCP" : "Web",
            execution ? "mcp-server" : null,
            until,
            executionBinding?.PreviewId
        );
    }

    private sealed record UserSession(bool Active, Guid IdentityId, Guid SessionId, DateTimeOffset ValidUntil);

    private sealed record Profile(Guid UserId, string Status, Guid? StudentId, Guid? TeacherId, Guid? AdministratorId);
}
