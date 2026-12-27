using System.Text.Json.Nodes;
using Npgsql;
using NUnit.Framework;

namespace Vairas.Scheduling.Tests;

/// <summary>AC-011 / AC-074: mandatory rules arrive as a versioned, sourced and verified catalogue imported by the schema owner.</summary>
[TestFixture, Category("Integration"), NonParallelizable]
public sealed class LegalCatalogueTests
{
    private PostgresFixture pg = null!;

    [OneTimeSetUp]
    public async Task Start()
    {
        pg = new();
        await pg.Start();
    }

    [OneTimeTearDown]
    public async Task Stop()
    {
        if (pg is not null)
        {
            await pg.DisposeAsync();
        }
    }

    private static JsonObject Demo() =>
        JsonNode
            .Parse(
                File.ReadAllText(Path.Combine(PostgresFixture.Root, "database", "legal-rules", "synthetic-demo.json"))
            )!
            .AsObject();

    private async Task<int> Import(string connection, JsonObject catalogue, bool allowSynthetic)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT scheduling_import_legal_rules(@catalogue::jsonb,@allow)",
            db
        );
        command.Parameters.AddWithValue("catalogue", catalogue.ToJsonString());
        command.Parameters.AddWithValue("allow", allowSynthetic);
        return (int)(await command.ExecuteScalarAsync())!;
    }

    private Task<object?> Count(string where) =>
        PostgresFixture.Scalar(
            pg.Owner,
            "SELECT count(*)::int FROM scheduling_rule_version WHERE source_reference='urn:synthetic:compose-policy' AND "
                + where
        );

    [Test]
    public async Task Catalogue_import_is_owner_only_idempotent_immutable_and_versioned()
    {
        var demo = Demo();
        // A synthetic catalogue is never accepted as a verified legal source unless the operator says so explicitly.
        var refused = Assert.ThrowsAsync<PostgresException>(async () => await Import(pg.Owner, demo, false));
        Assert.That(refused!.MessageText, Does.Contain("synthetic legal catalogue refused"));
        // The runtime role cannot publish mandatory rules at all.
        var denied = Assert.ThrowsAsync<PostgresException>(async () => await Import(pg.Runtime, demo, true));
        Assert.That(denied!.SqlState, Is.EqualTo("42501"));

        Assert.That(await Import(pg.Owner, demo, true), Is.EqualTo(7));
        Assert.That(
            await Count(
                "source_kind='Legal' AND verification_status='Verified' AND override_policy='Locked' AND school_id IS NULL AND decided_by_user_id IS NOT NULL"
            ),
            Is.EqualTo(7)
        );
        // Importing the same catalogue again changes nothing.
        Assert.That(await Import(pg.Owner, demo, true), Is.Zero);
        Assert.That(await Count("true"), Is.EqualTo(7));

        // A published revision cannot be rewritten: a different value under the same revision is refused.
        var rewritten = Demo();
        rewritten["rules"]![0]!["numericLimit"] = 50;
        var conflict = Assert.ThrowsAsync<PostgresException>(async () => await Import(pg.Owner, rewritten, true));
        Assert.That(conflict!.MessageText, Does.Contain("already published with different content"));

        // The change is published as the next revision with its own effective date; history is kept.
        var next = Demo();
        var rule = next["rules"]![0]!.AsObject();
        var second = JsonNode.Parse(rule.ToJsonString())!.AsObject();
        second["revision"] = 2;
        second["numericLimit"] = 50;
        second["effectiveFrom"] = "2031-01-01T00:00:00Z";
        next["rules"]!.AsArray().Add(second);
        Assert.That(await Import(pg.Owner, next, true), Is.EqualTo(1));
        Assert.That(await Count($"rule_id='{rule["ruleId"]}'"), Is.EqualTo(2));
        Assert.That(
            await Count(
                $"rule_id='{rule["ruleId"]}' AND revision=2 AND numeric_limit=50 AND effective_from='2031-01-01T00:00:00Z'"
            ),
            Is.EqualTo(1)
        );

        // Revisions must follow the published history, and every catalogue needs its recorded decision.
        var gap = Demo();
        gap["rules"]![1]!["revision"] = 3;
        Assert.That(
            Assert.ThrowsAsync<PostgresException>(async () => await Import(pg.Owner, gap, true))!.MessageText,
            Does.Contain("does not follow the published history")
        );
        var undecided = Demo();
        undecided["verification"]!["decision"] = "Pending";
        Assert.That(
            Assert.ThrowsAsync<PostgresException>(async () => await Import(pg.Owner, undecided, true))!.MessageText,
            Does.Contain("requires a recorded Verified decision")
        );
        var unknown = Demo();
        unknown["rules"]![2]!["ruleCode"] = "LEGAL_SOMETHING_ELSE";
        Assert.That(
            Assert.ThrowsAsync<PostgresException>(async () => await Import(pg.Owner, unknown, true))!.MessageText,
            Does.Contain("legal rule shape")
        );
    }

    [Test]
    public async Task Imported_rules_are_visible_to_the_runtime_inside_any_school_but_cannot_be_changed_by_it()
    {
        await Import(pg.Owner, Demo(), true);
        var school = Guid.NewGuid();
        await using var db = new NpgsqlConnection(pg.Runtime);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        await using (var scope = new NpgsqlCommand($"SELECT set_config('vairas.school_id','{school:D}',true)", db, tx))
        {
            await scope.ExecuteNonQueryAsync();
        }

        await using (
            var read = new NpgsqlCommand(
                "SELECT count(*)::int FROM scheduling_rule_version WHERE source_reference='urn:synthetic:compose-policy'",
                db,
                tx
            )
        )
        {
            Assert.That((int)(await read.ExecuteScalarAsync())!, Is.GreaterThanOrEqualTo(7));
        }

        await using var forge = new NpgsqlCommand(
            "UPDATE scheduling_rule_version SET numeric_limit=1 WHERE source_kind='Legal'",
            db,
            tx
        );
        Assert.ThrowsAsync<PostgresException>(async () => await forge.ExecuteNonQueryAsync());
    }
}
