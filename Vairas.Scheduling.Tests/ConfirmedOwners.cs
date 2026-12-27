using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Vairas.Scheduling.Business;

namespace Vairas.Scheduling.Tests;

/// <summary>The Chat service of a test: it vouches for a confirmed lesson action unless the test withdraws the permission.</summary>
internal sealed class ConfirmedOwners(TestWorld fixture) : IChatBackendClient
{
    public bool Permission = true;

    public Task<LessonAuthorization> AuthorizeActionAsync(LessonAuthorizationQuery query, CancellationToken ct) =>
        Task.FromResult(
            new LessonAuthorization(Permission, fixture.Clock.Now.AddSeconds(-1), fixture.Clock.Now.AddMinutes(1))
        );

    public async Task<DateTimeOffset> ConfirmAsync(
        SchedulingActor actor,
        Guid operation,
        string fingerprint,
        CancellationToken ct
    )
    {
        if (!Permission)
        {
            throw new UnprocessableEntityException(FailureReasons.ConfirmationInvalid);
        }

        return actor.ConfirmedAction is null
            ? await fixture.ConfirmAsync(actor, operation, fingerprint, ct)
            : (await AuthorizeActionAsync(new(actor.ConfirmedAction), ct)).ConfirmedAt!.Value;
    }
}
