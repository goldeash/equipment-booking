# Backend

The backend is an ASP.NET Core API on .NET 10 in the solution `backend/EquipmentBooking.slnx`. It serves the REST API under `/api/v1`, the interactive API reference at `/docs`, the health checks and, in production, the built frontend. The API contract is described in [docs/api](../api/README.md), the database in [docs/database](../database/README.md) and the AI features in [docs/assistant](../assistant/README.md).

## Projects and layers

| Project | Layer | Contents | Depends on |
|---|---|---|---|
| `src/EquipmentBooking.Domain` | Domain | Entities with their rules: bookings and their status machine, approval assessments, catalogue, maintenance, notifications, settings, users; value objects such as `DateRange` | nothing |
| `src/EquipmentBooking.Application` | Application | Use cases per feature (approval, assistant, auth, bookings, catalogue, loans, maintenance, notifications, settings, users), request validators, error types, ports (`IAppDbContext`, current user, tokens, password hashing, language models, e-mail) | Domain |
| `src/EquipmentBooking.Infrastructure` | Infrastructure | Entity Framework Core with PostgreSQL (configurations, migrations and their SQL scripts), JWT tokens and password hashing, the language model gateway for Groq, the background jobs | Application |
| `src/EquipmentBooking.Api` | Presentation | Controllers, error handling, middleware, authorization policies, rate limits, OpenAPI generation, hosting of the frontend | Application, Infrastructure |
| `tools/EquipmentBooking.DbSeeder` | Tool | Generator of the demo data, never deployed | Infrastructure |

Business rules live in the domain entities and the application services; the database enforces the most important ones a second time with constraints and triggers (overlapping bookings, allowed status changes, own requests of a manager), so a rule cannot be bypassed by a second client or a race between two requests. The rules and their enforcement points are listed in [integrity-and-transactions.md](../database/integrity-and-transactions.md).

## Request handling

| Concern | Implementation |
|---|---|
| Validation | FluentValidation validators for every request; a failed validation returns `400 validation.failed` with the errors per field |
| Errors | `ApiExceptionHandler` turns application errors into Problem Details with a stable `code`; every code and status is listed in the [error guide](../api/guides/errors.md), and the build fails when an endpoint returns a status its documentation does not list |
| Logging | Serilog structured logs; `CorrelationIdMiddleware` reads or creates `X-Correlation-Id` and adds it to every log entry and error response |
| Security headers | `SecurityHeadersMiddleware` sets the content type, frame, referrer and permissions policy headers; HTTPS redirection and HSTS outside development |
| Authentication | JWT access tokens valid for 15 minutes and a refresh token in an HttpOnly, SameSite=Strict cookie that is replaced on every refresh; passwords are hashed with PBKDF2 by the ASP.NET Core Identity password hasher |
| Authorization | Role policies for employee, department manager and administrator on every endpoint except sign in and the health checks; data rules (own bookings, own department) in the application services |
| Rate limits | A global limit per client and stricter policies for sign in (`authentication`) and the assistant (`assistant`, 10 messages per minute and user); details in the [rate limit guide](../api/guides/rate-limits.md) |
| Health | `/health/live` and `/health/ready` (database check), both with the deployed version |

## Background jobs

`DailyJobScheduler` runs four jobs once a day at local times of the organisation, without polling the database in between:

| Job | When | What it does |
|---|---|---|
| `overdue-loans` | 5 minutes after the common return time | Marks issued loans whose due time has passed as overdue and notifies the borrower and the administrators |
| `return-reminders` | Once a day | Reminds borrowers whose loan is due the next day |
| `expired-bookings` | Shortly after midnight and at startup | Cancels requests not decided by the end of their start date and approved bookings not collected by the end of their period |
| `data-retention` | Once a day | Anonymises personal data in returned loans after the retention period of the organisation |

`POST /internal/jobs/{name}/runs` starts a job on demand with the secret header `X-Job-Key` (setting `Jobs__TriggerKey`), so an external trigger can run the jobs when the free hosting instance was asleep.

## Configuration

All settings come from configuration and environment variables; no secret is stored in the repository. The variables of the API are listed with explanations in [backend/.env.example](../../backend/.env.example), and local development uses an `appsettings.Local.json` that is not committed. Running the API locally is described in the [root README](../../README.md#run-locally).

## Tests

| Project | Kind | Suites |
|---|---|---|
| `tests/EquipmentBooking.Domain.Tests` | Unit tests of the domain | Booking status machine and rules, date ranges, approval assessments, catalogue, maintenance, notifications, settings, users |
| `tests/EquipmentBooking.Application.Tests` | Unit tests of the application layer with NSubstitute | Approval policy and router, assistant input checks, assistant answer check and free runs, assistant metrics, organisation calendar, request validators |
| `tests/EquipmentBooking.Api.IntegrationTests` | Integration tests of the whole API against a PostgreSQL test database | Authentication and sessions, booking workflow from request to return, catalogue availability, database rules and triggers, operations (jobs, maintenance, users, settings), assistant with a scripted model, language model gateway, hosting of the frontend, OpenAPI contract |

The integration tests rebuild the schema of the test database from the migrations before they run and need the variables `EB_TEST_DB_OWNER_CONNECTION` and `EB_TEST_DB_APP_CONNECTION`; without them they are skipped. Changes to the assistant answer check were also verified by mutation: the new tests fail when the checked rule is switched off.

On 30 December 2026 the 310 tests passed, with a line coverage of the business logic (Domain and Application) of 90.2% and a branch coverage of 82.5%. The CI pipeline measures the coverage in every run and fails below 70%, see [docs/cicd](../cicd/README.md). The command for a local measurement is in the [root README](../../README.md#tests).
