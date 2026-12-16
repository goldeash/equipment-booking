# Equipment Booking

[![CI/CD](https://github.com/goldeash/equipment-booking/actions/workflows/ci-cd.yml/badge.svg?branch=main)](https://github.com/goldeash/equipment-booking/actions/workflows/ci-cd.yml)

Web-based equipment reservation and inventory management system with AI-assisted request handling. Employees find shared equipment and book it for date ranges, overlapping bookings are rejected, routine requests can be approved automatically and every other request goes to the department manager, administrators issue and receive items and keep the condition and maintenance history.

Bachelor diploma project, European Humanities University, by Denis Ivanets.

**Live application:** https://equipment-booking-56wo.onrender.com (interactive API reference at https://equipment-booking-56wo.onrender.com/docs). The free hosting instance sleeps after 15 minutes without requests, so the first page may take up to a minute to load.

## Features

- Catalogue search by keyword, category, location, features and availability on dates
- Booking requests that block the item; overlaps are rejected by the database, also for simultaneous requests, and an overdue loan blocks the item until it is returned
- Approval route with fixed policy checks (value threshold, specialised items, loan duration, approval switches) and a decision log that keeps the compared values of every check; a language model checks the purpose of routine requests and approves matching ones automatically, every other request goes to the manager
- AI assistant that finds equipment from a request in ordinary language with read only catalogue tools, checks every answer against the database before it is shown, uses several models with fallback and is protected against prompt injection
- Manager queue with the reasons for routing and the requester's return history; decline only with a comment; a manager never decides an own request
- Issue and return with condition, automatic overdue detection, return reminders and in-app notifications
- Automatic cancellation of requests not decided by the start date and of bookings not collected by the end date, with the reason of every cancellation recorded
- Maintenance records that take items out of service and cancel affected bookings after confirmation
- Users, roles (employee, department manager, administrator), departments and organisation settings
- Privacy notice, role based access and anonymisation of personal data after the retention period

## Technology

| Part | Technology |
|---|---|
| Backend | ASP.NET Core on .NET 10, layered architecture (Domain, Application, Infrastructure, Api), Entity Framework Core 10, FluentValidation, Serilog, JWT bearer authentication |
| AI | Microsoft.Extensions.AI with the OpenAI compatible API of Groq: gpt-oss-120b with tool calling, fallback models, gpt-oss-20b for the purpose check, Llama Prompt Guard 2 |
| Database | PostgreSQL 18 (Neon), migrations, reference tables, exclusion constraint, triggers enforcing the business rules, views, database roles with least privilege |
| Frontend | React 19, TypeScript, Vite, Mantine, TanStack Query, Zustand, react-hook-form, zod |
| API documentation | OpenAPI 3.1 generated at build and validated with Redocly CLI (`docs/api/schemas/openapi.json`), interactive reference at `/docs`, guides, tutorial and Markdown reference in [docs/api](docs/api/README.md) |
| Tests | xUnit v3, NSubstitute, Shouldly, coverlet; Vitest, Testing Library, MSW; Playwright |
| CI/CD and hosting | GitHub Actions, multi-stage Docker image in GitHub Container Registry, Render web service; see [docs/cicd](docs/cicd/README.md) |

## Repository structure

```
.github/workflows/       CI/CD and rollback workflows
backend/                 ASP.NET Core solution (EquipmentBooking.slnx)
  src/                   Domain, Application, Infrastructure, Api
  tests/                 Domain, Application and API integration tests
  tools/                 Demo data generator (not deployed)
frontend/                React single page application
database/                DDL script generated from the migrations, login roles script, data dictionary query
docs/                    Documentation: backend, API, database, frontend, AI assistant, CI/CD, personal data
tools/                   Generator of the Markdown API reference, evaluation and dialog scripts of the assistant, CI helper scripts
Dockerfile               Production image: the API serves the built frontend
render.yaml              Render Blueprint of the production service
```

## Diploma criteria

| Criterion | Implementation | Documentation and evidence |
|---|---|---|
| Database | Migrations and SQL rules in `backend/src/EquipmentBooking.Infrastructure/Persistence`, DDL script and login roles in `database/` | [docs/database](docs/database/README.md): data dictionary, logical schema, integrity and transactions, roles, versioning, test data |
| Back-end | `backend/`: ASP.NET Core API in layers Domain, Application, Infrastructure, Api; tests in `backend/tests` | [docs/backend](docs/backend/README.md): layers, business rules, tests; coverage of the business logic in every CI run (minimum 70%), deployed API at https://equipment-booking-56wo.onrender.com |
| API documentation | OpenAPI 3.1 generated from the code: `docs/api/schemas/openapi.json` | [docs/api](docs/api/README.md): getting started, tutorial, guides, reference; interactive reference at https://equipment-booking-56wo.onrender.com/docs |
| Front-end | `frontend/`: React single page application; unit and integration tests next to the code, end-to-end tests in `frontend/e2e` (mocked API) and `frontend/e2e-server` (real API and database) | [docs/frontend](docs/frontend/README.md): architecture, routes, user flows, technology choices, tests |
| AI assistant | `backend/src/EquipmentBooking.Application/Assistant` (assistant, tools, prompts), `backend/src/EquipmentBooking.Infrastructure/Ai` (Groq models, fallback, purpose check), `frontend/src/features/assistant` | [docs/assistant](docs/assistant/README.md): description, architecture, model choice, prompts, API, limitations, user guide, [example dialogs](docs/assistant/dialogs.md), [purpose check examples](docs/assistant/purpose-checks.md), [evaluation](docs/assistant/evaluation.md) |
| CI/CD | [.github/workflows](.github/workflows), [Dockerfile](Dockerfile), [render.yaml](render.yaml) | [docs/cicd](docs/cicd/README.md): pipeline, artifacts, environments, deployment, rollback; runs in the Actions tab |

## Run locally

Prerequisites: .NET SDK 10, Node.js 24 or later, PostgreSQL 17 or later with `psql`.

### 1. Create and fill the database

Create an empty database; the user that creates it becomes its owner and runs the next steps (no password is stored in the repository, every value below is chosen by you):

```bash
createdb equipment_booking
```

Create the structure and the reference data from the migrations:

```bash
cd backend
dotnet tool restore
export ConnectionStrings__Migrations="Host=localhost;Database=equipment_booking;Username=<owner>;Password=<owner password>"
dotnet ef database update --project src/EquipmentBooking.Infrastructure --startup-project src/EquipmentBooking.Infrastructure
cd ..
```

Without the .NET tools the same structure is created by `psql -d equipment_booking -f database/ddl/equipment_booking.sql`.

Create the login roles of the application:

```bash
psql -d equipment_booking -v api_password=<eb_api password> -v readonly_password=<eb_readonly password> -f database/scripts/create_login_roles.sql
```

Load the demo data (60 users, 140 items, about 3,500 bookings; details in [docs/database/test-data.md](docs/database/test-data.md)), still with `ConnectionStrings__Migrations` set:

```bash
export EB_DEMO_PASSWORD="<password of the demo accounts, at least 12 characters>"
dotnet run --project backend/tools/EquipmentBooking.DbSeeder
```

The demo accounts are `admin@company.example`, `manager@company.example` and `employee@company.example` with the password from `EB_DEMO_PASSWORD`. All database documents are listed in [docs/database/README.md](docs/database/README.md).

### 2. Configure and start the API

In development the API reads `backend/src/EquipmentBooking.Api/appsettings.Local.json` (not committed) or environment variables, see [backend/.env.example](backend/.env.example). It connects with the `eb_api` login, never as the owner; add `SSL Mode=Require` for a hosted database:

```json
{
  "ConnectionStrings": { "Default": "Host=localhost;Database=equipment_booking;Username=eb_api;Password=<eb_api password>" },
  "Jwt": { "SigningKey": "<at least 32 characters>" }
}
```

```bash
dotnet run --project backend/src/EquipmentBooking.Api --launch-profile http
```

The API listens on http://localhost:5186 with the interactive reference at http://localhost:5186/docs.

### 3. Start the frontend

```bash
cd frontend
npm ci
npm run dev
```

Open http://localhost:5173 and sign in with a demo account; `/api` is proxied to the API.

## Tests

```bash
dotnet test --solution backend/EquipmentBooking.slnx
```

The integration tests need a separate PostgreSQL test database given by `EB_TEST_DB_OWNER_CONNECTION` and `EB_TEST_DB_APP_CONNECTION`; without them they are skipped. Coverage of the business logic (Domain and Application):

```bash
dotnet test --solution backend/EquipmentBooking.slnx --coverlet --coverlet-output-format cobertura --coverlet-include "[EquipmentBooking.Domain]*" --coverlet-include "[EquipmentBooking.Application]*"
```

Frontend unit and integration tests, lint, and end-to-end tests in a real browser (the first run downloads Chromium):

```bash
cd frontend
npm test
npm run lint
npx playwright install chromium
npm run test:e2e
```

The end-to-end test against the real API needs a running API that serves the built frontend and a database with the demo data; CI runs it on the test database:

```bash
EB_E2E_URL=http://localhost:8080 EB_E2E_PASSWORD=<password of the demo accounts> npm run test:e2e:server
```

## Deployment

Every push to `main` runs the [CI/CD workflow](.github/workflows/ci-cd.yml): formatting and lint checks, build, unit and integration tests with a coverage gate, vulnerability checks and documentation checks. When they pass, the workflow builds the container image, publishes it to GitHub Container Registry, applies the database migrations and deploys the image to Render, then waits until the new version reports itself healthy. The production image serves the API and the built frontend from one origin. Pipeline, environments, secrets and rollback are described in [docs/cicd](docs/cicd/README.md).

## Documentation

| Topic | Location |
|---|---|
| Backend: layers, business rules, configuration, tests | [docs/backend](docs/backend/README.md) |
| Database: data dictionary, schema, integrity, roles, versioning, test data | [docs/database](docs/database/README.md) |
| Frontend architecture, flows and tests | [docs/frontend](docs/frontend/README.md) |
| API documentation: getting started, tutorial, guides, reference, specification | [docs/api](docs/api/README.md) |
| AI assistant: architecture, prompts, limitations, user guide, example dialogs, evaluation | [docs/assistant](docs/assistant/README.md) |
| CI/CD pipeline, environments, deployment and rollback | [docs/cicd](docs/cicd/README.md) |
| Personal data and processors | [docs/legal/processors.md](docs/legal/processors.md) |
| Third-party licences | [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) |
