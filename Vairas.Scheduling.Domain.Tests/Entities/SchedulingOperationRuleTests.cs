namespace Vairas.Scheduling.Domain.Tests.Entities;

[TestFixture, Category("Unit")]
public sealed class SchedulingOperationRuleTests
{
    private static RuleVersion Version(Guid id, string verificationStatus)
    {
        return new RuleVersion(
            id,
            Guid.NewGuid(),
            1,
            RuleCodes.MandatoryLegal.First(),
            RuleSourceKinds.Legal,
            null,
            null,
            "Hard",
            "Locked",
            RuleScopeKinds.School,
            null,
            4,
            "lessons",
            verificationStatus,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            null
        );
    }

    [Test]
    public void An_operation_keeps_one_row_for_each_verified_rule_version_it_was_decided_by()
    {
        var operation = Guid.NewGuid();
        var (first, second, unverified) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        RuleVersion[] applied =
        [
            Version(first, "Verified"),
            Version(unverified, "Pending"),
            Version(second, "Verified"),
            Version(first, "Verified"),
        ];

        var rows = SchedulingOperationRule.ForVerified(operation, applied);

        Assert.That(rows.Select(x => x.RuleVersionId), Is.EqualTo(new[] { first, second }));
        Assert.That(rows.Select(x => x.OperationId), Is.All.EqualTo(operation));
    }

    [Test]
    public void An_operation_decided_by_no_verified_rule_keeps_no_rows()
    {
        var rows = SchedulingOperationRule.ForVerified(Guid.NewGuid(), [Version(Guid.NewGuid(), "Pending")]);

        Assert.That(rows, Is.Empty);
    }
}
