namespace Vairas.Scheduling.Domain.Tests.Constants;

[TestFixture, Category("Unit")]
public sealed class FailureReasonsTests
{
    private static IEnumerable<FailureReason> Reasons()
    {
        return typeof(FailureReasons)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(x => x.FieldType == typeof(FailureReason))
            .Select(x => (FailureReason)x.GetValue(null)!);
    }

    [Test]
    public void Every_reason_has_a_code_in_capitals_and_a_sentence()
    {
        var reasons = Reasons().ToArray();

        Assert.That(reasons, Is.Not.Empty);
        Assert.Multiple(() =>
        {
            foreach (var reason in reasons)
            {
                Assert.That(reason.Code, Does.Match("^[A-Z][A-Z0-9_]*$"));
                Assert.That(reason.Message, Is.Not.Empty.And.EndsWith("."), reason.Code);
            }
        });
    }

    [Test]
    public void No_two_reasons_share_a_code()
    {
        var repeated = Reasons().GroupBy(x => x.Code).Where(x => x.Count() > 1).Select(x => x.Key);

        Assert.That(repeated, Is.Empty);
    }

    [Test]
    public void The_reasons_other_services_and_the_web_client_rely_on_keep_their_codes()
    {
        Assert.Multiple(() =>
        {
            Assert.That(FailureReasons.ValidationFailed.Code, Is.EqualTo("VALIDATION_FAILED"));
            Assert.That(FailureReasons.InvalidEvent.Code, Is.EqualTo("INVALID_EVENT"));
            Assert.That(FailureReasons.QueryWindowExceeded.Code, Is.EqualTo("QUERY_WINDOW_EXCEEDED"));
            Assert.That(FailureReasons.DraftIncomplete.Code, Is.EqualTo("DRAFT_INCOMPLETE"));
            Assert.That(FailureReasons.ConfirmationInvalid.Code, Is.EqualTo("CONFIRMATION_INVALID"));
            Assert.That(FailureReasons.DependencyUnavailable.Code, Is.EqualTo("DEPENDENCY_UNAVAILABLE"));
        });
    }

    [Test]
    public void A_refusal_of_the_owning_service_keeps_the_code_that_service_gave()
    {
        var reason = FailureReasons.ReportedByOwner("VEHICLE_NOT_ROADWORTHY");

        Assert.That(reason.Code, Is.EqualTo("VEHICLE_NOT_ROADWORTHY"));
        Assert.That(reason.Message, Is.EqualTo("The service that owns this data refused the operation."));
    }

    [Test]
    public void A_recorded_rejection_answers_the_outcome_the_operation_kept()
    {
        var reason = FailureReasons.RecordedRejection("RESOURCE_UNAVAILABLE");

        Assert.That(reason.Code, Is.EqualTo("RESOURCE_UNAVAILABLE"));
        Assert.That(reason.Message, Is.EqualTo("The operation was refused before and is refused the same way again."));
    }
}
