namespace Vairas.Scheduling.Domain.Tests.Exceptions;

[TestFixture, Category("Unit")]
public sealed class VairasBaseExceptionTests
{
    private static readonly FailureReason Reason = new("RESOURCE_UNAVAILABLE", "The time is taken.");

    private static IEnumerable<TestCaseData> Kinds()
    {
        yield return new TestCaseData(new BadRequestException(Reason)).SetName("Bad request");
        yield return new TestCaseData(new UnauthorizedException(Reason)).SetName("Unauthorized");
        yield return new TestCaseData(new ForbiddenException(Reason)).SetName("Forbidden");
        yield return new TestCaseData(new NotFoundException(Reason)).SetName("Not found");
        yield return new TestCaseData(new ConflictException(Reason)).SetName("Conflict");
        yield return new TestCaseData(new UnprocessableEntityException(Reason)).SetName("Unprocessable entity");
        yield return new TestCaseData(new ServiceUnavailableException(Reason)).SetName("Service unavailable");
        yield return new TestCaseData(new OperationPendingException(Reason)).SetName("Operation pending");
    }

    [TestCaseSource(nameof(Kinds))]
    public void Every_kind_of_refusal_keeps_its_reason_and_speaks_its_sentence(VairasBaseException exception)
    {
        Assert.That(exception.Reason, Is.SameAs(Reason));
        Assert.That(exception.Message, Is.EqualTo("The time is taken."));
        Assert.That(exception.InnerException, Is.Null);
    }

    [Test]
    public void A_refusal_keeps_the_failure_that_caused_it()
    {
        var cause = new TimeoutException();

        var exception = new ServiceUnavailableException(Reason, cause);

        Assert.That(exception.InnerException, Is.SameAs(cause));
    }
}
