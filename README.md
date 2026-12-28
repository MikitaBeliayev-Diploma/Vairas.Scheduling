# Vairas Scheduling

School-scoped lesson planning and booking service (ASP.NET Core 10, PostgreSQL, EF Core/Npgsql). It owns practical and
theory lesson allocation, cross-school resource conflict prevention (PostgreSQL exclusion constraints), the physical
lesson lifecycle, vehicle booking gates and the lesson outbox/inbox. Learning Tracking owns attendance and credit;
Vehicle Management owns operational eligibility.

## Projects

| Project | Responsibility |
|---|---|
| `Vairas.Scheduling` | HTTP API: `Controllers/<Subject>` with their requests and responses, `Configuration/`, `Middleware/`, `Security/`, typed clients of the owner services in `Integrations/`, `Workers/` |
| `Vairas.Scheduling.Business` | Services by subject, commands, DTOs, repository and client interfaces, events |
| `Vairas.Scheduling.Domain` | Entities with their state changes, the rule engine, exceptions, the vocabulary of refusal reasons and stored words |
| `Vairas.Scheduling.Persistence` | `SchedulingDbContext`, entity configurations, repositories, unit of work, migrations, reservation authority |
| `Vairas.Scheduling.Domain.Tests` | Unit tests of the rule engine, the entities and the reason vocabulary |
| `Vairas.Scheduling.Business.Tests` | Unit tests of the services on Moq doubles; no Docker |
| `Vairas.Scheduling.Tests` | PostgreSQL rules and the API over HTTP (Testcontainers), the four-service tests with Authentication, User Management and School Management, unit tests of API classes |

## Dependencies

PostgreSQL 17, Authentication (tokens), User Management, School Management; optionally Vehicle, Learning, Chat, and
a Service Bus broker for the outbox/inbox. Origin `https://localhost:7300`.

## Essential configuration

Options are bound and validated at startup (`Configuration/OptionsConfiguration.cs`). Use `__` in environment variables.

| Section | Required |
|---|---|
| `ConnectionStrings:Scheduling` | always (restricted runtime role) |
| `ConnectionStrings:Outbox` / `ConnectionStrings:ReservationAuthority` | only when `Outbox:Enabled` / `Inbox:Enabled` |
| `Authentication` | HTTPS `Authority` and `Issuer`, audiences, `WorkloadClients` allowlist |
| `Dependencies` | HTTPS `AuthBaseUrl`, `UserManagementBaseUrl`, `SchoolBaseUrl`; `ClientId`/`ClientSecret`/`Scope` |
| `Scheduling` | limits and `ConfirmedLessonActionsEnabled`; the cross-school learner conflict check is always on and has no switch |
| `Outbox`, `Inbox` | broker `ConnectionString`, topics; disabled integrations need no credentials |

## Run locally

```powershell
dotnet run --project Vairas.Scheduling --launch-profile https
```

The full local stack (databases, roles, broker emulator) is started from `../local/Start.ps1`.
Database bootstrap and grants: `database/*.sql`; EF migrations are applied by the migration role, never on startup.

## Tests

```powershell
./scripts/verify.ps1 -SkipIntegration           # build, unit tests of three projects, 70 % coverage gates; no Docker
./scripts/verify.ps1                            # the same and the PostgreSQL / HTTP tests (Docker)
```

Domain is measured by `Domain.Tests` and Business by `Business.Tests`; each must reach 70 % of lines.

## Refusals

On `/api/v1` a refusal carries the code of its kind in `code` (`VALIDATION_FAILED`, `AUTHENTICATION_REQUIRED`,
`ACCESS_DENIED`, `NOT_FOUND`, `RESOURCE_CONFLICT`, `BUSINESS_RULE_REJECTED`, `DEPENDENCY_UNAVAILABLE`, and
`OPERATION_PENDING` with status 202 while the outcome of an operation is still being settled), the stable code of
what exactly was refused in `reason` and a sentence for a person in `title`. On `/internal/v1` `code` is the code of
the reason itself. The reasons are listed in `Domain/Constants/FailureReasons.cs`. A transaction that cannot
be opened, because the database does not answer or another writer holds the lock longer than three seconds, is 503
and nothing is written. A failure of the database inside an open transaction is not translated: it is answered as 500
`INTERNAL_ERROR` and logged whole.

Contract notes: [CONTRACT-NOTES.md](CONTRACT-NOTES.md). API exports: `api/`. Extended notes, validation reports and
evidence: `../../Documentation/Communication/Api/scheduling.openapi.yaml` (published contract) and `../../Documentation/Database/scheduling/` (database).

## Tests and coverage

Requirements: .NET SDK 10 and Docker (PostgreSQL integration tests start a throw-away container via Testcontainers).

```powershell
dotnet test Vairas.Scheduling.slnx                  # unit + integration tests
dotnet test Vairas.Scheduling.slnx --collect:"XPlat Code Coverage" --settings coverage.runsettings --results-directory TestResults   # measure coverage
```

**Coverage report:** [docs/coverage/README.md](docs/coverage/README.md) (summary, per-assembly table, least covered files); machine-readable `docs/coverage/coverage-summary.json` and `docs/coverage/index.html` (per-file table). The raw cobertura XML of a local run is written to `TestResults/`.