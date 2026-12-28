namespace Vairas.Scheduling.Business.Tests.Services;

/// <summary>
/// AC-013, AC-016 and AC-055: every step of a scheduling request is denied to a caller without permission and to another
/// school, before the reservations of all schools are read, and the refusal tells nothing about the request.
/// </summary>
[TestFixture, Category("Unit")]
public sealed class PlanningDenialTests
{
    public enum Step
    {
        Submit,
        Generate,
        Confirm,
    }

    [Test]
    public async Task A_step_without_permission_is_denied_before_the_reservations_are_read(
        [Values] Step step,
        [Values("no access", "not an administrator")] string missing
    )
    {
        var (w, request) = await RequestReadyFor(step);
        w.Allowed = missing != "no access";
        w.Admin = false;

        await AssertDeniedWithoutEffect(w, request, step, w.School, 403, "ACCESS_DENIED");
    }

    [Test]
    public async Task An_administrator_of_another_school_is_answered_as_if_the_request_did_not_exist([Values] Step step)
    {
        // The world admits the caller to any school, so only the ownership of the request is left to refuse the step.
        var (w, request) = await RequestReadyFor(step);

        await AssertDeniedWithoutEffect(w, request, step, Guid.NewGuid(), 404, "NOT_FOUND");
    }

    [Test]
    public async Task A_learner_the_school_does_not_admit_is_denied_before_the_reservations_are_read(
        [Values(Step.Submit, Step.Generate)] Step step
    )
    {
        var (w, request) = await RequestReadyFor(step);
        w.ParticipantsEligible = false;

        await AssertDeniedWithoutEffect(w, request, step, w.School, 403, "ACCESS_DENIED");
    }

    private static async Task<(TestWorld World, Guid Request)> RequestReadyFor(Step step)
    {
        var w = new TestWorld();
        var requests = w.Services.Requests;
        var draft = await requests.DraftAsync(null, w.Inputs, Guid.NewGuid(), w.Actor, default);
        if (step != Step.Submit)
        {
            await requests.SubmitAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        }

        if (step == Step.Confirm)
        {
            await requests.GenerateAsync(w.School, draft.RequestId, new(1), Guid.NewGuid(), w.Actor, default);
        }

        return (w, draft.RequestId);
    }

    private static async Task AssertDeniedWithoutEffect(
        TestWorld w,
        Guid request,
        Step step,
        Guid school,
        int status,
        string reason
    )
    {
        var requests = w.Services.Requests;
        var before = State(w);
        w.Reads = 0;

        var error = BusinessAssert.ThrowsBusinessAsync(async () =>
        {
            switch (step)
            {
                case Step.Submit:
                    await requests.SubmitAsync(school, request, new(1), Guid.NewGuid(), w.Actor, default);
                    break;
                case Step.Generate:
                    await requests.GenerateAsync(school, request, new(1), Guid.NewGuid(), w.Actor, default);
                    break;
                default:
                    await requests.ConfirmAsync(school, request, new(1), Guid.NewGuid(), w.Actor, default);
                    break;
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That((error.HttpStatus(), error.Reason.Code), Is.EqualTo((status, reason)));
            Assert.That(w.Reads, Is.Zero, "the reservations of all schools were read");
            Assert.That(State(w), Is.EqualTo(before));
            Assert.That(w.Store.Rows.OfType<Lesson>(), Is.Empty);
        });
        w.Allowed = w.Admin = w.ParticipantsEligible = true;
        Assert.That((await requests.GetAsync(w.School, request, w.Actor, default)).Revision, Is.EqualTo(1));
    }

    private static (RequestStatus Status, int Candidates) State(TestWorld w)
    {
        return (
            w.Store.Rows.OfType<SchedulingRequest>().Single().Status,
            w.Store.Rows.OfType<CandidateLesson>().Count()
        );
    }
}
