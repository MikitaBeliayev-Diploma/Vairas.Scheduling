# Vairas.Scheduling — code coverage

**Line coverage 77.51 %** (6471/8349 executable lines), branch coverage 66.93 % — threshold 70 % **met**. Generated 2026-12-27.

| Assembly | Line % | Lines | Branch % |
|---|---:|---:|---:|
| Vairas.Scheduling | 47.12 | 1122/2381 | 41.67 |
| Vairas.Scheduling.Business | 89.24 | 3532/3958 | 72.79 |
| Vairas.Scheduling.Domain | 94.88 | 797/840 | 80.41 |
| Vairas.Scheduling.Persistence | 87.18 | 1020/1170 | 89.47 |

## How it was measured

- Tool: coverlet (`XPlat Code Coverage`) driven by `Backend/local/coverage.py`; settings `Vairas.Scheduling/coverage.runsettings` (migrations and test assemblies excluded).
- Test projects: `Vairas.Scheduling.Business.Tests`, `Vairas.Scheduling.Domain.Tests`, `Vairas.Scheduling.Tests`; line hits of all test projects of the service are merged (maximum per line), so shared code is never counted twice.
- Filter: `TestCategory!=Broker`. Broker tests need the Service Bus emulator and are executed (and passed) separately by `local/test_all.py`.
- The numbers are measured line coverage, not a statement about functional completeness; acceptance status is tracked in `Verification/ba-traceability.md` of the project workspace.

## Reproduce

```powershell
cd Backend
py -3 local/coverage.py --services Vairas.Scheduling --filter "TestCategory!=Broker" --threshold 70
```

## Files

`coverage-summary.json` (machine-readable, per file) and `index.html` (per-file table, lowest coverage first) are in this folder.

## Least covered files

| File | Line % | Lines |
|---|---:|---:|
| `Controllers/AssistantPreviews/AssistantPreviewsController.cs` | 0.0 | 0/21 |
| `Controllers/ConfirmedLessons/ConfirmedLessonsController.cs` | 0.0 | 0/24 |
| `Controllers/LearningIntegration/LearningIntegrationController.cs` | 0.0 | 0/7 |
| `Controllers/LessonReviews/LessonReviewsController.cs` | 0.0 | 0/21 |
| `Controllers/NotificationSource/NotificationSourceController.cs` | 0.0 | 0/4 |
| `Controllers/Planning/PlanningController.cs` | 0.0 | 0/191 |
| `Integrations/ProviderOrigin.cs` | 0.0 | 0/5 |
| `Integrations/RuleScopeResponse.cs` | 0.0 | 0/7 |
