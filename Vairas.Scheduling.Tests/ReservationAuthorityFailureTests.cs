using NUnit.Framework;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Persistence;

namespace Vairas.Scheduling.Tests;

/// <summary>AC-096: an unavailable cross-school reservation authority fails closed with a non-disclosing 503, never 500.</summary>
[TestFixture, Category("Unit")]
public sealed class ReservationAuthorityFailureTests
{
    [TestCase("")]
    [TestCase("Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2;Pooling=false")]
    public void Unreachable_authority_is_a_service_unavailable_outcome(string connection)
    {
        var authority = new ReservationAuthority(connection);
        var error = Assert.ThrowsAsync<ServiceUnavailableException>(async () =>
            await authority.ReadAsync(
                Guid.NewGuid(),
                [Guid.NewGuid()],
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddHours(1),
                default
            )
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("RESERVATION_AUTHORITY_UNAVAILABLE"));
    }
}
