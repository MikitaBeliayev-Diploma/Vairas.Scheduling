namespace Vairas.Scheduling.Tests.Workers;

[TestFixture, Category("Unit")]
public sealed class InboxWorkerTests
{
    private static (string Id, BinaryData Body) Envelope(
        Action<Dictionary<string, object?>, Dictionary<string, object?>>? change = null
    )
    {
        var id = Guid.NewGuid();
        var user = Guid.NewGuid();
        var headers = new Dictionary<string, object?>
        {
            ["eventId"] = id,
            ["eventType"] = "UserDeactivated",
            ["eventVersion"] = 1,
            ["occurredAt"] = "2030-01-10T13:59:00Z",
            ["producer"] = "user",
            ["correlationId"] = "c",
            ["aggregateId"] = user,
            ["aggregateVersion"] = 3,
        };
        var payload = new Dictionary<string, object?> { ["userId"] = user, ["deactivatedAt"] = "2030-01-10T13:59:00Z" };
        change?.Invoke(headers, payload);
        return (id.ToString("D"), BinaryData.FromString(JsonSerializer.Serialize(new { headers, payload })));
    }

    [Test]
    public void Decode_accepts_the_user_management_envelope_and_fingerprints_its_exact_body()
    {
        var (id, body) = Envelope();
        var message = InboxWorker.Decode(id, "UserDeactivated", body);
        Assert.Multiple(() =>
        {
            Assert.That(message.EventId.ToString("D"), Is.EqualTo(id));
            Assert.That(message.UserRevision, Is.EqualTo(3));
            Assert.That(message.Fingerprint, Does.Match("^[0-9a-f]{64}$"));
            Assert.That(InboxWorker.Decode(id, "UserDeactivated", body).Fingerprint, Is.EqualTo(message.Fingerprint));
        });
    }

    [TestCase("message-id")]
    [TestCase("subject")]
    [TestCase("type")]
    [TestCase("version")]
    [TestCase("producer")]
    [TestCase("aggregate")]
    [TestCase("revision")]
    [TestCase("missing")]
    [TestCase("json")]
    [TestCase("oversized")]
    public void Decode_rejects_inconsistent_envelopes(string variant)
    {
        var (id, body) = Envelope(
            variant switch
            {
                "type" => (h, _) => h["eventType"] = "UserCreated",
                "version" => (h, _) => h["eventVersion"] = 2,
                "producer" => (h, _) => h["producer"] = "school",
                "aggregate" => (h, _) => h["aggregateId"] = Guid.NewGuid(),
                "revision" => (h, _) => h["aggregateVersion"] = 0,
                "missing" => (_, p) => p.Remove("userId"),
                _ => null,
            }
        );
        if (variant == "message-id")
        {
            id = Guid.NewGuid().ToString("D");
        }

        if (variant == "json")
        {
            body = BinaryData.FromString("{\"headers\":");
        }

        if (variant == "oversized")
        {
            body = BinaryData.FromString(new string(' ', 16385));
        }

        var error = BusinessAssert.ThrowsBusiness(() =>
            InboxWorker.Decode(id, variant == "subject" ? "UserCreated" : "UserDeactivated", body)
        );
        Assert.That(error!.Reason.Code, Is.EqualTo("INVALID_EVENT"));
    }
}
