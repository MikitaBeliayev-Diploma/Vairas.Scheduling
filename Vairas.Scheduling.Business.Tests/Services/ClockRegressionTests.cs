using NUnit.Framework;
using Vairas.Scheduling.Business;

namespace Vairas.Scheduling.Tests;

/// <summary>
/// The system clock can step back (time synchronisation). The database requires released_at >= created_at,
/// so a release must never carry a time earlier than the claim it releases.
/// </summary>
[TestFixture, Category("Unit")]
public sealed class ClockRegressionTests
{
    [TestCase("cancel")]
    [TestCase("reschedule")]
    public async Task A_release_after_the_clock_stepped_back_is_not_recorded_before_the_claim(string command)
    {
        var w = new TestWorld();
        var service = w.Services;
        var lesson = await service.Lessons.CreateAsync(
            w.Practical(),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        w.Clock.Now = w.Clock.Now.AddSeconds(-2);
        if (command == "cancel")
        {
            await service.Lessons.CancelAsync(
                w.School,
                lesson.LessonId,
                new(1, "Cancelled"),
                Guid.NewGuid(),
                w.Actor,
                default
            );
        }
        else
        {
            await service.Lessons.RescheduleAsync(
                w.School,
                lesson.LessonId,
                new(1, lesson.StartsAt.AddHours(2), lesson.EndsAt.AddHours(2), "Moved"),
                Guid.NewGuid(),
                w.Actor,
                default
            );
        }

        var released = w
            .Store.Rows.OfType<ReservationClaim>()
            .Where(x => x.Status == ReservationStatus.Released)
            .ToArray();
        Assert.That(released, Is.Not.Empty);
        Assert.That(released.All(x => x.ReleasedAt >= x.CreatedAt), Is.True);
    }
}

/// <summary>US-009 / AC-021: the earlier states of a lesson are retained and readable by whoever may read the lesson.</summary>
[TestFixture, Category("Unit")]
public sealed class LessonHistoryTests
{
    [Test]
    public async Task A_moved_and_cancelled_lesson_shows_what_it_was_before_each_change()
    {
        var w = new TestWorld();
        var service = w.Services;
        var lesson = await service.Lessons.CreateAsync(
            w.Practical(),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        Assert.That(w.LastAllocating, Is.True, "a booking is a new allocation: an identity hold applies to it");
        Assert.That(await service.Lessons.ListChangesAsync(w.School, lesson.LessonId, w.Actor, default), Is.Empty);
        // Reading as a participant asks School without the allocation flag, so an identity hold does not hide an existing lesson.
        w.Admin = false;
        await service.Lessons.GetAsync(w.School, lesson.LessonId, w.Actor, default);
        Assert.That(w.LastAllocating, Is.False);
        w.Admin = true;
        await service.Lessons.RescheduleAsync(
            w.School,
            lesson.LessonId,
            new(1, lesson.StartsAt.AddHours(2), lesson.EndsAt.AddHours(2), "Moved"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        await service.Lessons.CancelAsync(
            w.School,
            lesson.LessonId,
            new(2, "Cancelled"),
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var history = await service.Lessons.ListChangesAsync(w.School, lesson.LessonId, w.Actor, default);
        Assert.That(history.Select(x => x.Revision), Is.Ordered.Ascending);
        Assert.That(history, Has.Count.EqualTo(2));
        Assert.That(history[0].PreviousStartsAt, Is.EqualTo(lesson.StartsAt));
        Assert.That(history[1].PreviousStartsAt, Is.EqualTo(lesson.StartsAt.AddHours(2)));
        Assert.That(history.All(x => x.PreviousStatus == LessonStatus.Scheduled), Is.True);
    }
}
