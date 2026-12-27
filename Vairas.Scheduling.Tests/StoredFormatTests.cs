using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using Vairas.Scheduling.Business;

namespace Vairas.Scheduling.Tests;

/// <summary>
/// What the service stores and reads back later: the fingerprint of a command, the answer kept for a repeated call,
/// the inputs and the frozen basis of a scheduling request, the payload of an event and the commands of the gates. A
/// row written by one build is read by the next, so the names and the order of these properties are fixed here, as
/// literal JSON.
/// </summary>
[TestFixture, Category("Unit")]
public sealed class StoredFormatTests
{
    private static string Hash(string json) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

    private static SchedulingOperation Operation(TestWorld w, Guid operation) =>
        w.Store.Rows.OfType<SchedulingOperation>().Single(x => x.Id == operation);

    private static string Event(TestWorld w, Guid lesson, string type, int version) =>
        w
            .Store.Rows.OfType<OutboxMessage>()
            .Single(x => x.AggregateId == lesson && x.EventType == type && x.AggregateVersion == version)
            .Payload;

    /// <summary>The canonical form a command is hashed in: properties in ordinal order, the caller beside the payload.</summary>
    private static string Command(TestWorld w, string action, string target, string payload) =>
        $$"""{"action":"{{action}}","channel":"Web","confirmationId":null,"identityId":"{{w.Actor.IdentityId}}","payload":{{payload}},"school":"{{w.School}}","target":{{target}},"userId":"{{w.Actor.UserId}}","version":1,"workload":null}""";

    private static string Quoted(Guid id) => $"\"{id}\"";

    private static string PracticalLesson(
        TestWorld w,
        Guid lesson,
        string status,
        int version,
        string startsAt,
        string endsAt,
        string actualStart,
        string actualEnd,
        string reason
    ) =>
        $$"""{"lessonId":"{{lesson}}","schoolId":"{{w.School}}","kind":"Practical","status":"{{status}}","version":{{version}},"startsAt":"{{startsAt}}","endsAt":"{{endsAt}}","actualStart":{{actualStart}},"actualEnd":{{actualEnd}},"teacherId":"{{w.Teacher}}","enrollmentId":"{{w.Enrollment}}","studentId":"{{w.Student}}","vehicleId":"{{w.Vehicle}}","groupId":null,"groupMembershipRevision":null,"reason":{{reason}}}""";

    private static string TheoryLesson(TestWorld w, Guid lesson, string status, int version) =>
        $$"""{"lessonId":"{{lesson}}","schoolId":"{{w.School}}","kind":"Theory","status":"{{status}}","version":{{version}},"startsAt":"2030-01-08T08:00:00+00:00","endsAt":"2030-01-08T08:45:00+00:00","actualStart":null,"actualEnd":null,"teacherId":"{{w.Teacher}}","enrollmentId":null,"studentId":null,"vehicleId":null,"groupId":"{{w.Group}}","groupMembershipRevision":1,"reason":null}""";

    [Test]
    public async Task A_practical_lesson_is_fingerprinted_by_its_trimmed_request_and_kind_and_stored_as_this_answer()
    {
        var w = new TestWorld();
        var operation = Guid.NewGuid();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Practical() with
            {
                Reason = "  Extra practice  ",
            },
            LessonKind.Practical,
            operation,
            w.Actor,
            default
        );
        var stored = Operation(w, operation);
        Assert.Multiple(() =>
        {
            Assert.That(
                stored.Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "CreateLesson",
                            "null",
                            $$$"""{"kind":"Practical","request":{"branchId":"{{{w.Branch}}}","category":"B","endsAt":"2030-01-07T08:45:00\u002B00:00","enrollmentId":"{{{w.Enrollment}}}","groupId":null,"reason":"Extra practice","schoolId":"{{{w.School}}}","startsAt":"2030-01-07T08:00:00\u002B00:00","studentId":"{{{w.Student}}}","teacherId":"{{{w.Teacher}}}","vehicleId":"{{{w.Vehicle}}}"}}"""
                        )
                    )
                )
            );
            Assert.That(
                stored.ResultJson,
                Is.EqualTo(
                    PracticalLesson(
                        w,
                        lesson.LessonId,
                        "Scheduled",
                        1,
                        "2030-01-07T08:00:00+00:00",
                        "2030-01-07T08:45:00+00:00",
                        "null",
                        "null",
                        "\"Extra practice\""
                    )
                )
            );
            Assert.That(
                (stored.Status, stored.HttpStatus, stored.OutcomeCode, stored.Reason, stored.ResultLessonId),
                Is.EqualTo((OperationStatus.Committed, 201, "COMMITTED", "Extra practice", (Guid?)lesson.LessonId))
            );
            Assert.That(
                Event(w, lesson.LessonId, "LessonScheduled", 1),
                Is.EqualTo(
                    $$"""{"schoolId":"{{w.School}}","lessonId":"{{lesson.LessonId}}","lessonKind":"Practical","teacherId":"{{w.Teacher}}","enrollmentId":"{{w.Enrollment}}","vehicleId":"{{w.Vehicle}}","startsAt":"2030-01-07T08:00:00+00:00","endsAt":"2030-01-07T08:45:00+00:00"}"""
                )
            );
        });
    }

    [Test]
    public async Task A_theory_lesson_without_a_reason_leaves_the_reason_out_of_its_fingerprint()
    {
        var w = new TestWorld();
        var operation = Guid.NewGuid();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Theory(DateTimeOffset.Parse("2030-01-08T08:00:00Z")),
            LessonKind.Theory,
            operation,
            w.Actor,
            default
        );
        var stored = Operation(w, operation);
        Assert.Multiple(() =>
        {
            Assert.That(
                stored.Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "CreateLesson",
                            "null",
                            $$$"""{"kind":"Theory","request":{"branchId":"{{{w.Branch}}}","category":"B","endsAt":"2030-01-08T08:45:00\u002B00:00","enrollmentId":null,"groupId":"{{{w.Group}}}","schoolId":"{{{w.School}}}","startsAt":"2030-01-08T08:00:00\u002B00:00","studentId":null,"teacherId":"{{{w.Teacher}}}","vehicleId":null}}"""
                        )
                    )
                )
            );
            Assert.That(stored.ResultJson, Is.EqualTo(TheoryLesson(w, lesson.LessonId, "Scheduled", 1)));
            Assert.That(stored.Reason, Is.Null);
            Assert.That(
                Event(w, lesson.LessonId, "LessonScheduled", 1),
                Is.EqualTo(
                    $$"""{"schoolId":"{{w.School}}","lessonId":"{{lesson.LessonId}}","lessonKind":"Theory","teacherId":"{{w.Teacher}}","groupId":"{{w.Group}}","startsAt":"2030-01-08T08:00:00+00:00","endsAt":"2030-01-08T08:45:00+00:00"}"""
                )
            );
        });
    }

    [Test]
    public async Task Moving_completing_and_correcting_a_lesson_are_fingerprinted_and_stored_in_these_forms()
    {
        var w = new TestWorld();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Practical(),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var id = lesson.LessonId;
        var move = Guid.NewGuid();
        var moved = new RescheduleLessonCommand(
            1,
            lesson.StartsAt.AddHours(2),
            lesson.EndsAt.AddHours(2),
            "Teacher asked"
        );
        await w.Services.Lessons.RescheduleAsync(w.School, id, moved, move, w.Actor, default);
        var complete = Guid.NewGuid();
        await w.Services.Lessons.CompleteAsync(
            w.School,
            id,
            new(2, moved.StartsAt, moved.EndsAt),
            complete,
            w.Actor,
            default
        );
        var correct = Guid.NewGuid();
        await w.Services.Lessons.CorrectAsync(
            w.School,
            id,
            new(3, moved.StartsAt.AddMinutes(1), moved.EndsAt.AddMinutes(1), "Verified evidence"),
            correct,
            w.Actor,
            default
        );
        Assert.Multiple(() =>
        {
            var movedRow = Operation(w, move);
            Assert.That(
                movedRow.Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "Reschedule",
                            Quoted(id),
                            """{"endsAt":"2030-01-07T10:45:00\u002B00:00","expectedVersion":1,"reason":"Teacher asked","startsAt":"2030-01-07T10:00:00\u002B00:00"}"""
                        )
                    )
                )
            );
            Assert.That(
                movedRow.ResultJson,
                Is.EqualTo(
                    PracticalLesson(
                        w,
                        id,
                        "Scheduled",
                        2,
                        "2030-01-07T10:00:00+00:00",
                        "2030-01-07T10:45:00+00:00",
                        "null",
                        "null",
                        "null"
                    )
                )
            );
            Assert.That(
                (movedRow.TargetLessonId, movedRow.ExpectedLessonRevision, movedRow.HttpStatus, movedRow.Reason),
                Is.EqualTo(((Guid?)id, (int?)1, 200, "Teacher asked"))
            );
            Assert.That(
                Event(w, id, "LessonRescheduled", 2),
                Is.EqualTo(
                    $$"""{"schoolId":"{{w.School}}","lessonId":"{{id}}","lessonKind":"Practical","teacherId":"{{w.Teacher}}","enrollmentId":"{{w.Enrollment}}","vehicleId":"{{w.Vehicle}}","startsAt":"2030-01-07T10:00:00+00:00","endsAt":"2030-01-07T10:45:00+00:00","previousStartsAt":"2030-01-07T08:00:00+00:00","previousEndsAt":"2030-01-07T08:45:00+00:00"}"""
                )
            );

            var completedRow = Operation(w, complete);
            Assert.That(
                completedRow.Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "CompleteLesson",
                            Quoted(id),
                            """{"from":"2030-01-07T10:00:00\u002B00:00","reason":null,"to":"2030-01-07T10:45:00\u002B00:00","version":2}"""
                        )
                    )
                )
            );
            Assert.That(
                completedRow.ResultJson,
                Is.EqualTo(
                    PracticalLesson(
                        w,
                        id,
                        "Completed",
                        3,
                        "2030-01-07T10:00:00+00:00",
                        "2030-01-07T10:45:00+00:00",
                        "\"2030-01-07T10:00:00+00:00\"",
                        "\"2030-01-07T10:45:00+00:00\"",
                        "null"
                    )
                )
            );
            Assert.That(
                (completedRow.TargetLessonId, completedRow.ExpectedLessonRevision, completedRow.Reason),
                Is.EqualTo(((Guid?)id, (int?)2, (string?)null))
            );
            Assert.That(
                Event(w, id, "LessonCompleted", 3),
                Is.EqualTo(
                    $$"""{"schoolId":"{{w.School}}","lessonId":"{{id}}","lessonKind":"Practical","teacherId":"{{w.Teacher}}","enrollmentId":"{{w.Enrollment}}","vehicleId":"{{w.Vehicle}}","startsAt":"2030-01-07T10:00:00+00:00","endsAt":"2030-01-07T10:45:00+00:00","scheduledDurationMinutes":45}"""
                )
            );

            var correctedRow = Operation(w, correct);
            Assert.That(
                correctedRow.Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "CorrectActualInterval",
                            Quoted(id),
                            """{"from":"2030-01-07T10:01:00\u002B00:00","reason":"Verified evidence","to":"2030-01-07T10:46:00\u002B00:00","version":3}"""
                        )
                    )
                )
            );
            Assert.That(
                correctedRow.ResultJson,
                Is.EqualTo(
                    PracticalLesson(
                        w,
                        id,
                        "Completed",
                        4,
                        "2030-01-07T10:00:00+00:00",
                        "2030-01-07T10:45:00+00:00",
                        "\"2030-01-07T10:01:00+00:00\"",
                        "\"2030-01-07T10:46:00+00:00\"",
                        "null"
                    )
                )
            );
            Assert.That(
                (correctedRow.TargetLessonId, correctedRow.ExpectedLessonRevision, correctedRow.Reason),
                Is.EqualTo(((Guid?)id, (int?)3, "Verified evidence"))
            );
        });
    }

    [Test]
    public async Task Cancelling_a_lesson_is_fingerprinted_by_the_expected_version_and_the_reason()
    {
        var w = new TestWorld();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Theory(DateTimeOffset.Parse("2030-01-08T08:00:00Z")),
            LessonKind.Theory,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var operation = Guid.NewGuid();
        await w.Services.Lessons.CancelAsync(
            w.School,
            lesson.LessonId,
            new(1, "Group is away"),
            operation,
            w.Actor,
            default
        );
        var stored = Operation(w, operation);
        Assert.Multiple(() =>
        {
            Assert.That(
                stored.Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "Cancel",
                            Quoted(lesson.LessonId),
                            """{"expectedVersion":1,"reason":"Group is away"}"""
                        )
                    )
                )
            );
            Assert.That(stored.ResultJson, Is.EqualTo(TheoryLesson(w, lesson.LessonId, "Cancelled", 2)));
            Assert.That(
                Event(w, lesson.LessonId, "LessonCancelled", 2),
                Is.EqualTo(
                    $$"""{"schoolId":"{{w.School}}","lessonId":"{{lesson.LessonId}}","lessonKind":"Theory","teacherId":"{{w.Teacher}}","groupId":"{{w.Group}}","cancelledAt":"2030-01-10T14:00:00+00:00"}"""
                )
            );
        });
    }

    [Test]
    public async Task A_refused_command_is_stored_with_its_code_and_status_and_is_refused_the_same_way_again()
    {
        var w = new TestWorld();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Practical(),
            LessonKind.Practical,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var operation = Guid.NewGuid();
        var first = Business.ThrowsBusinessAsync(async () =>
            await w.Services.Lessons.CancelAsync(
                w.School,
                lesson.LessonId,
                new(7, "Stale"),
                operation,
                w.Actor,
                default
            )
        );
        var stored = Operation(w, operation);
        var again = Business.ThrowsBusinessAsync(async () =>
            await w.Services.Lessons.CancelAsync(
                w.School,
                lesson.LessonId,
                new(7, "Stale"),
                operation,
                w.Actor,
                default
            )
        );
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.TypeOf<ConflictException>());
            Assert.That(first.Reason.Code, Is.EqualTo("REVISION_CONFLICT"));
            Assert.That(
                (stored.Status, stored.HttpStatus, stored.OutcomeCode, stored.ResultJson, stored.Reason),
                Is.EqualTo((OperationStatus.Rejected, 409, "REVISION_CONFLICT", "{}", "Stale"))
            );
            Assert.That(
                stored.Fingerprint,
                Is.EqualTo(
                    Hash(Command(w, "Cancel", Quoted(lesson.LessonId), """{"expectedVersion":7,"reason":"Stale"}"""))
                )
            );
            Assert.That(again, Is.TypeOf<ConflictException>());
            Assert.That(again.Reason.Code, Is.EqualTo("REVISION_CONFLICT"));
        });
    }

    [Test]
    public async Task A_scheduling_request_keeps_its_inputs_its_frozen_basis_and_the_answers_of_its_commands()
    {
        var w = new TestWorld();
        var s = w.Services;
        var createDraft = Guid.NewGuid();
        var draft = await s.Requests.DraftAsync(null, w.Inputs, createDraft, w.Actor, default);
        var request = draft.RequestId;
        var reviseDraft = Guid.NewGuid();
        await s.Requests.DraftAsync(request, w.Inputs with { ExpectedRevision = 1 }, reviseDraft, w.Actor, default);
        var submit = Guid.NewGuid();
        await s.Requests.SubmitAsync(w.School, request, new(2), submit, w.Actor, default);
        var generate = Guid.NewGuid();
        await s.Requests.GenerateAsync(w.School, request, new(2), generate, w.Actor, default);
        var confirm = Guid.NewGuid();
        var confirmed = await s.Requests.ConfirmAsync(w.School, request, new(2), confirm, w.Actor, default);

        string Inputs(string expectedRevision) =>
            $$"""{"enrollmentIds":["{{w.Enrollment}}"],"expectedRevision":{{expectedRevision}},"groupIds":["{{w.Group}}"],"planningEnd":"2030-01-09","planningStart":"2030-01-07","programVersionId":"{{w.Programme}}","recurrences":null,"ruleVersionIds":null,"schoolId":"{{w.School}}","teacherIds":["{{w.Teacher}}"],"vehicleIds":["{{w.Vehicle}}"],"windows":[{"endsAt":"2030-01-10T00:00:00\u002B00:00","startsAt":"2030-01-07T00:00:00\u002B00:00"}]}""";
        string StoredInputs(string expectedRevision) =>
            $$"""{"schoolId":"{{w.School}}","programVersionId":"{{w.Programme}}","enrollmentIds":["{{w.Enrollment}}"],"groupIds":["{{w.Group}}"],"teacherIds":["{{w.Teacher}}"],"vehicleIds":["{{w.Vehicle}}"],"planningStart":"2030-01-07","planningEnd":"2030-01-09","ruleVersionIds":null,"windows":[{"startsAt":"2030-01-07T00:00:00+00:00","endsAt":"2030-01-10T00:00:00+00:00"}],"expectedRevision":{{expectedRevision}},"recurrences":null}""";
        string Answer(int revision, string status) =>
            $$"""{"requestId":"{{request}}","revision":{{revision}},"schoolId":"{{w.School}}","status":"{{status}}","missingItems":[]}""";
        string Practical(string day) =>
            $$"""{"schoolId":"{{w.School}}","branchId":"{{w.Branch}}","teacherId":"{{w.Teacher}}","category":"B","startsAt":"2030-01-{{day}}T08:00:00+00:00","endsAt":"2030-01-{{day}}T08:45:00+00:00","enrollmentId":"{{w.Enrollment}}","studentId":"{{w.Student}}","vehicleId":"{{w.Vehicle}}","groupId":null}""";
        var theory =
            $$"""{"schoolId":"{{w.School}}","branchId":"{{w.Branch}}","teacherId":"{{w.Teacher}}","category":"B","startsAt":"2030-01-09T08:00:00+00:00","endsAt":"2030-01-09T08:45:00+00:00","enrollmentId":null,"studentId":null,"vehicleId":null,"groupId":"{{w.Group}}"}""";
        string Snapshot(string day, string subject) =>
            $$"""{"schoolId":"{{w.School}}","schoolRevision":1,"actingUserId":"{{w.Actor.UserId}}","teacherId":"{{w.Teacher}}","branchId":"{{w.Branch}}","allowed":true,"administrator":true,"ruleOwner":true,"canCorrect":true,"teacherAssessor":true,"teacherMember":true,{{subject}},"startsAt":"2030-01-{{day}}T08:00:00+00:00","endsAt":"2030-01-{{day}}T08:45:00+00:00","validUntil":"2030-01-10T14:01:00+00:00"}""";
        var learner = $$"""
            "enrollmentId":"{{w.Enrollment}}","studentId":"{{w.Student}}","groupId":null,"membershipRevision":null,"category":"B","participants":[]
            """.Trim();
        var group = $$"""
            "enrollmentId":null,"studentId":null,"groupId":"{{w.Group}}","membershipRevision":1,"category":"B","participants":[{"enrollmentId":"{{w.Enrollment}}","studentId":"{{w.Student}}"}]
            """.Trim();
        var catalogue = string.Join(
            ",",
            w.Store.Rows.OfType<SchedulingRuleVersion>().Select(x => x.Id).Order().Select(Quoted)
        );
        var rows = w.Store.Rows.OfType<SchedulingRequest>().OrderBy(x => x.Revision).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(
                Operation(w, createDraft).Fingerprint,
                Is.EqualTo(Hash(Command(w, "CreateDraft", "null", Inputs("null"))))
            );
            Assert.That(Operation(w, createDraft).ResultJson, Is.EqualTo(Answer(1, "Draft")));
            Assert.That(Operation(w, createDraft).HttpStatus, Is.EqualTo(201));
            Assert.That(
                Operation(w, reviseDraft).Fingerprint,
                Is.EqualTo(Hash(Command(w, "ReviseDraft", Quoted(request), Inputs("1"))))
            );
            Assert.That(Operation(w, reviseDraft).ResultJson, Is.EqualTo(Answer(2, "Draft")));
            Assert.That(
                (Operation(w, reviseDraft).RequestId, Operation(w, reviseDraft).RequestRevision),
                Is.EqualTo(((Guid?)request, (int?)1))
            );
            Assert.That(
                Operation(w, submit).Fingerprint,
                Is.EqualTo(Hash(Command(w, "SubmitRequest", Quoted(request), """{"expectedRevision":2}""")))
            );
            Assert.That(Operation(w, submit).ResultJson, Is.EqualTo(Answer(2, "Submitted")));
            Assert.That(
                Operation(w, generate).Fingerprint,
                Is.EqualTo(Hash(Command(w, "GenerateProposal", Quoted(request), """{"expectedRevision":2}""")))
            );
            Assert.That(
                Operation(w, generate).ResultJson,
                Is.EqualTo(
                    $$"""{"requestId":"{{request}}","revision":2,"status":"Ready","lessons":[{{Practical(
                        "07"
                    )}}],"theoryLessons":[{{theory}}],"issues":[],"unmetPreferences":[]}"""
                )
            );
            Assert.That(
                Operation(w, confirm).Fingerprint,
                Is.EqualTo(Hash(Command(w, "ConfirmSchedule", Quoted(request), """{"expectedRevision":2}""")))
            );
            Assert.That(
                Operation(w, confirm).ResultJson,
                Is.EqualTo(
                    $$"""{"operationId":"{{confirm}}","status":"Committed","lessonIds":[{{string.Join(
                        ",",
                        confirmed.LessonIds.Select(Quoted)
                    )}}],"code":"COMMITTED"}"""
                )
            );
            Assert.That(
                (Operation(w, confirm).RequestId, Operation(w, confirm).RequestRevision),
                Is.EqualTo(((Guid?)request, (int?)2))
            );
            Assert.That(rows[0].InputsJson, Is.EqualTo(StoredInputs("null")));
            Assert.That(rows[1].InputsJson, Is.EqualTo(StoredInputs("1")));
            Assert.That(
                rows[1].BasisJson,
                Is.EqualTo(
                    $$"""{"plan":{"schoolId":"{{w.School}}","programVersionId":"{{w.Programme}}","version":"1","complete":true,"demands":[{"demandId":"00000000-0000-0000-0000-000000000001","kind":"Practical","durationMinutes":45,"count":1,"options":[{{Practical(
                        "07"
                    )}},{{Practical(
                        "08"
                    )}}]},{"demandId":"00000000-0000-0000-0000-000000000002","kind":"Theory","durationMinutes":45,"count":1,"options":[{{theory}}]}]},"snapshots":[{{Snapshot(
                        "07",
                        learner
                    )}},{{Snapshot("08", learner)}},{{Snapshot("09", group)}}],"catalogueRuleIds":[{{catalogue}}]}"""
                )
            );
        });
    }

    [Test]
    public async Task Publishing_a_rule_is_fingerprinted_by_the_whole_request_with_its_defaults()
    {
        var w = new TestWorld();
        var operation = Guid.NewGuid();
        var rule = await w.Services.Rules.PublishAsync(
            new PublishSchedulingRuleCommand(
                w.School,
                RuleCodes.SchoolMaxPracticalLessonsPerWeek,
                2,
                0,
                "Lessons",
                "School",
                w.Clock.Now,
                "Synthetic policy",
                Reason: "School decision"
            ),
            operation,
            w.Actor,
            default
        );
        var stored = Operation(w, operation);
        Assert.Multiple(() =>
        {
            Assert.That(
                stored.Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "PublishRule",
                            "null",
                            $$"""{"effectiveFrom":"2030-01-10T14:00:00\u002B00:00","effectiveTo":null,"expectedRevision":0,"reason":"School decision","ruleId":null,"ruleType":"MAX_PRACTICAL_LESSONS_PER_WEEK","schoolId":"{{w.School}}","scopeKind":"School","scopeResourceId":null,"severity":"Hard","sourceReference":"Synthetic policy","unit":"Lessons","value":2}"""
                        )
                    )
                )
            );
            Assert.That(
                stored.ResultJson,
                Is.EqualTo(
                    $$"""{"ruleVersionId":"{{rule.RuleVersionId}}","ruleId":"{{rule.RuleId}}","revision":1,"status":"Verified"}"""
                )
            );
            Assert.That((stored.HttpStatus, stored.Reason), Is.EqualTo((201, "School decision")));
        });
    }

    [Test]
    public async Task An_assessment_appointment_is_fingerprinted_and_stored_in_these_forms()
    {
        var w = new TestWorld();
        var definition = Guid.NewGuid();
        var readiness = Guid.NewGuid();
        var create = Guid.NewGuid();
        var appointment = await w.Services.Assessments.CreateAsync(
            new CreateAssessmentAppointmentCommand(
                w.School,
                w.Enrollment,
                definition,
                readiness,
                w.Teacher,
                w.Branch,
                w.Practical().StartsAt,
                w.Practical().EndsAt,
                "Repeated assessment",
                w.Vehicle
            ),
            create,
            w.Actor,
            default
        );
        var cancel = Guid.NewGuid();
        await w.Services.Assessments.CancelAsync(
            w.School,
            appointment.AppointmentId,
            new(1, "Learner is ill"),
            cancel,
            w.Actor,
            default
        );
        string Answer(string status, int version) =>
            $$"""{"appointmentId":"{{appointment.AppointmentId}}","schoolId":"{{w.School}}","status":"{{status}}","version":{{version}},"startsAt":"2030-01-07T08:00:00+00:00","endsAt":"2030-01-07T08:45:00+00:00"}""";
        Assert.Multiple(() =>
        {
            Assert.That(
                Operation(w, create).Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "CreateAssessment",
                            "null",
                            $$"""{"assessmentDefinitionVersionId":"{{definition}}","branchId":"{{w.Branch}}","endsAt":"2030-01-07T08:45:00\u002B00:00","enrollmentId":"{{w.Enrollment}}","readinessEvaluationId":"{{readiness}}","reason":"Repeated assessment","schoolId":"{{w.School}}","startsAt":"2030-01-07T08:00:00\u002B00:00","teacherId":"{{w.Teacher}}","vehicleId":"{{w.Vehicle}}"}"""
                        )
                    )
                )
            );
            Assert.That(Operation(w, create).ResultJson, Is.EqualTo(Answer("Scheduled", 1)));
            Assert.That(
                (Operation(w, create).HttpStatus, Operation(w, create).ResultAppointmentId),
                Is.EqualTo((201, (Guid?)appointment.AppointmentId))
            );
            Assert.That(
                Operation(w, cancel).Fingerprint,
                Is.EqualTo(
                    Hash(
                        Command(
                            w,
                            "CancelAssessment",
                            Quoted(appointment.AppointmentId),
                            """{"expectedVersion":1,"reason":"Learner is ill"}"""
                        )
                    )
                )
            );
            Assert.That(Operation(w, cancel).ResultJson, Is.EqualTo(Answer("Cancelled", 2)));
            Assert.That(Operation(w, cancel).TargetAppointmentId, Is.EqualTo(appointment.AppointmentId));
        });
    }

    [Test]
    public async Task A_vehicle_block_and_its_release_are_fingerprinted_by_the_workload_and_the_request()
    {
        var w = new TestWorld();
        var block = new CreateVehicleBlockCommand(
            w.School,
            Guid.NewGuid(),
            w.Vehicle,
            "Maintenance",
            "RejectIfFutureBookings"
        );
        var blocked = await w.Services.Blocks.BlockAsync(block, "vehicle-management", default);
        var release = new ReleaseVehicleBlockCommand(w.School, block.OperationId, Guid.NewGuid(), "Reactivated");
        await w.Services.Blocks.ReleaseAsync(blocked.BlockId!.Value, release, "vehicle-management", default);
        var commands = w.Store.Rows.OfType<GateCommand>().ToDictionary(x => x.Id);
        string Answer(string status) =>
            $$"""{"operationId":"{{block.OperationId}}","vehicleId":"{{w.Vehicle}}","status":"{{status}}","updatedAt":"2030-01-10T14:00:00+00:00","blockId":"{{blocked.BlockId}}","errorCode":null}""";
        Assert.Multiple(() =>
        {
            var stored = commands[block.OperationId];
            Assert.That(
                stored.Fingerprint,
                Is.EqualTo(
                    Hash(
                        $$$"""{"workload":"vehicle-management","r":{"schoolId":"{{{w.School}}}","operationId":"{{{block.OperationId}}}","vehicleId":"{{{w.Vehicle}}}","reason":"Maintenance","conflictPolicy":"RejectIfFutureBookings"}}"""
                    )
                )
            );
            Assert.That(
                (stored.Kind, stored.HttpStatus, stored.ResultJson),
                Is.EqualTo(("Block", 201, Answer("Active")))
            );
            var released = commands[release.ReleaseOperationId];
            Assert.That(
                released.Fingerprint,
                Is.EqualTo(
                    Hash(
                        $$$"""{"workload":"vehicle-management","block":"{{{blocked.BlockId}}}","r":{"schoolId":"{{{w.School}}}","operationId":"{{{block.OperationId}}}","releaseOperationId":"{{{release.ReleaseOperationId}}}","reason":"Reactivated"}}"""
                    )
                )
            );
            Assert.That(
                (released.Kind, released.HttpStatus, released.ResultJson),
                Is.EqualTo(("Release", 200, Answer("Released")))
            );
        });
    }

    [Test]
    public async Task A_school_transition_keeps_its_request_as_this_json_and_is_fingerprinted_by_it()
    {
        var w = new TestWorld();
        var lesson = await w.Services.Lessons.CreateAsync(
            w.Theory(w.Clock.Now.AddDays(1)),
            LessonKind.Theory,
            Guid.NewGuid(),
            w.Actor,
            default
        );
        var replacement = new Participant(Guid.NewGuid(), Guid.NewGuid());
        var operation = Guid.NewGuid();
        var request = new PrepareSchoolTransitionCommand(
            w.School,
            operation,
            w.Actor.UserId,
            1,
            2,
            "Group",
            w.Group,
            w.Clock.Now,
            false,
            null,
            null,
            [new(lesson.LessonId, 1, 2, [replacement])]
        );
        await w.Services.Transitions.PrepareAsync(request, default);
        w.Decision = new(w.School, operation, 1, 2, Wire.Hash(request), true, "LocalApplied");
        await w.Services.Transitions.TransitionAsync(w.School, operation, "commit", default);
        var stored = w.Store.Rows.OfType<SchoolTransition>().Single();
        var payload =
            $$"""{"schoolId":"{{w.School}}","operationId":"{{operation}}","actorUserId":"{{w.Actor.UserId}}","beforeRevision":1,"afterRevision":2,"targetKind":"Group","targetId":"{{w.Group}}","effectiveFrom":"2030-01-10T14:00:00+00:00","reducesEligibility":false,"resourceKind":null,"resourceId":null,"rosters":[{"lessonId":"{{lesson.LessonId}}","expectedRevision":1,"membershipRevision":2,"participants":[{"enrollmentId":"{{replacement.EnrollmentId}}","studentId":"{{replacement.StudentId}}"}]}]}""";
        Assert.Multiple(() =>
        {
            Assert.That(stored.PayloadJson, Is.EqualTo(payload));
            Assert.That(stored.Fingerprint, Is.EqualTo(Hash(payload)));
            Assert.That(stored.Fingerprint, Is.EqualTo(Wire.Hash(request)));
            Assert.That(
                (stored.Status, stored.BeforeRevision, stored.AfterRevision),
                Is.EqualTo(("Committed", 1L, 2L))
            );
            Assert.That(
                Event(w, lesson.LessonId, "LessonParticipantsChanged", 2),
                Is.EqualTo(
                    $$"""{"schoolId":"{{w.School}}","lessonId":"{{lesson.LessonId}}","lessonKind":"Theory","teacherId":"{{w.Teacher}}","groupId":"{{w.Group}}","groupMembershipRevision":2}"""
                )
            );
        });
    }
}
