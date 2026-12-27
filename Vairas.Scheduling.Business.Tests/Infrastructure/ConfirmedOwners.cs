namespace Vairas.Scheduling.Business.Tests.Infrastructure;

/// <summary>
/// The Chat service of a test, behind a mock of <see cref="IChatBackendClient"/>: it vouches for a confirmed lesson
/// action unless the test withdraws the permission.
/// </summary>
public sealed class ConfirmedOwners : ITestDoubles
{
    private readonly Mock<IChatBackendClient> chatBackendClient = new(MockBehavior.Strict);
    private readonly TestWorld fixture;
    public bool Permission = true;

    public ConfirmedOwners(TestWorld fixture)
    {
        this.fixture = fixture;
        chatBackendClient
            .Setup(x => x.AuthorizeActionAsync(It.IsAny<LessonAuthorizationQuery>(), It.IsAny<CancellationToken>()))
            .Returns((LessonAuthorizationQuery query, CancellationToken ct) => AuthorizeActionAsync(query, ct));
        chatBackendClient
            .Setup(x =>
                x.ConfirmAsync(
                    It.IsAny<SchedulingActor>(),
                    It.IsAny<Guid>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (SchedulingActor actor, Guid operation, string fingerprint, CancellationToken ct) =>
                    ConfirmAsync(actor, operation, fingerprint, ct)
            );
    }

    public IEnumerable<object> Doubles => [chatBackendClient.Object];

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
