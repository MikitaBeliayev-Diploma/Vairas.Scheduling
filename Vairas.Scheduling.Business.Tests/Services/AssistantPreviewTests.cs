namespace Vairas.Scheduling.Business.Tests.Services;

[TestFixture, Category("Unit")]
public sealed class AssistantPreviewTests
{
    [Test]
    public async Task Booking_preview_writes_no_facts_claims_operations_or_events()
    {
        var w = new TestWorld();
        var before = Wire.Save(w.Store.Rows);
        var response = await w.Services.Previews.BookingPreviewAsync(w.Practical(), w.Actor, default);
        Assert.That(response.Kind, Is.EqualTo("Booking"));
        Assert.That(response.PreviewVersion, Is.EqualTo("scheduling-preview/1"));
        Assert.That(Wire.Save(w.Store.Rows), Is.EqualTo(before));
        Assert.That(w.Confirms, Is.Zero);
    }

    [Test]
    public async Task Rescheduling_preview_excludes_the_original_claims_but_preserves_every_row()
    {
        var w = new TestWorld();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Practical(),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var before = Wire.Save(w.Store.Rows);
        var preview = await w.Services.Previews.ReschedulingPreviewAsync(
            w.School,
            lesson.LessonId,
            new(lesson.Version, lesson.StartsAt.AddMinutes(15), lesson.EndsAt.AddMinutes(15), "Synthetic move"),
            w.Actor,
            default
        );
        Assert.That(preview.Kind, Is.EqualTo("Rescheduling"));
        Assert.That(Wire.Save(w.Store.Rows), Is.EqualTo(before));
        BusinessAssert.ThrowsBusinessAsync(() =>
            w.Services.Previews.ReschedulingPreviewAsync(
                w.School,
                lesson.LessonId,
                new(99, lesson.StartsAt, lesson.EndsAt, "Stale"),
                w.Actor,
                default
            )
        );
    }

    [Test]
    public async Task Preview_is_stable_and_requires_current_administrator_vehicle_and_conflict_checks()
    {
        var w = new TestWorld();
        var first = await w.Services.Previews.BookingPreviewAsync(w.Practical(), w.Actor, default);
        var again = await w.Services.Previews.BookingPreviewAsync(w.Practical(), w.Actor, default);
        Assert.That(first.SourceRevisions.GetRawText(), Is.EqualTo(again.SourceRevisions.GetRawText()));
        w.Admin = false;
        BusinessAssert.ThrowsBusinessAsync(() =>
            w.Services.Previews.BookingPreviewAsync(w.Practical(), w.Actor, default)
        );
        w.Admin = true;
        w.VehicleEligible = false;
        BusinessAssert.ThrowsBusinessAsync(() =>
            w.Services.Previews.BookingPreviewAsync(w.Practical(), w.Actor, default)
        );
        w.VehicleEligible = true;
        await w.Services.Lessons.CreateAsync(w.Practical(), LessonKind.Practical, Guid.NewGuid(), w.Actor, default);
        BusinessAssert.ThrowsBusinessAsync(() =>
            w.Services.Previews.BookingPreviewAsync(w.Practical(), w.Actor, default)
        );
    }
}
