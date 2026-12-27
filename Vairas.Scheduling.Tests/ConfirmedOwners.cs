extern alias SchedulingContracts;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Vairas.Scheduling.Business;
using LessonAction = SchedulingContracts::Vairas.ConfirmedActions.LessonAction;
using LessonActionBinding = SchedulingContracts::Vairas.ConfirmedActions.LessonActionBinding;
using LessonActionReceipt = SchedulingContracts::Vairas.ConfirmedActions.LessonActionReceipt;
using LessonActions = SchedulingContracts::Vairas.ConfirmedActions.LessonActions;
using LessonAuthorization = SchedulingContracts::Vairas.ConfirmedActions.LessonAuthorization;
using LessonAuthorizationQuery = SchedulingContracts::Vairas.ConfirmedActions.LessonAuthorizationQuery;

namespace Vairas.Scheduling.Tests;

internal sealed class ConfirmedOwners(TestWorld fixture) : IOwners
{
    public bool Permission = true;

    public Task<LessonAuthorization> AuthorizeActionAsync(LessonAuthorizationQuery query, CancellationToken ct) =>
        Task.FromResult(
            new LessonAuthorization(Permission, fixture.Clock.Now.AddSeconds(-1), fixture.Clock.Now.AddMinutes(1))
        );

    public Task<SchoolSnapshot> SchoolAsync(
        CreateLessonCommand r,
        SchedulingActor a,
        CancellationToken ct,
        bool allocating = true
    ) => fixture.SchoolAsync(r, a, ct, allocating);

    public Task<SchoolSnapshot> AccessAsync(Guid school, SchedulingActor a, CancellationToken ct) =>
        fixture.AccessAsync(school, a, ct);

    public Task<VehicleSnapshot> VehicleAsync(CreateLessonCommand r, CancellationToken ct) =>
        fixture.VehicleAsync(r, ct);

    public Task<LearningPlan> PlanAsync(SchedulingRequestInputs i, SchedulingActor a, CancellationToken ct) =>
        fixture.PlanAsync(i, a, ct);

    public Task<AssessmentEvidence> AssessmentAsync(
        CreateAssessmentAppointmentCommand r,
        SchedulingActor a,
        CancellationToken ct
    ) => fixture.AssessmentAsync(r, a, ct);

    public Task<TrainingRequirementEvidence> RequirementAsync(
        Guid school,
        Guid enrollment,
        LessonKind kind,
        SchedulingActor a,
        CancellationToken ct
    ) => fixture.RequirementAsync(school, enrollment, kind, a, ct);

    public Task ConfirmRuleScopeAsync(PublishSchedulingRuleCommand r, SchedulingActor a, CancellationToken ct) =>
        fixture.ConfirmRuleScopeAsync(r, a, ct);

    public Task<string[]> ConfirmDraftReferencesAsync(
        SchedulingRequestInputs d,
        SchedulingActor a,
        CancellationToken ct
    ) => fixture.ConfirmDraftReferencesAsync(d, a, ct);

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
