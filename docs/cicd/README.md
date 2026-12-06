# CI/CD pipeline

Every change of the repository is checked, tested and packaged automatically; every change of `main` that passes all checks is deployed to production without manual steps.

| | |
|---|---|
| Tool | GitHub Actions, workflows in [.github/workflows](../../.github/workflows) |
| Main workflow | [ci-cd.yml](../../.github/workflows/ci-cd.yml): on every push to `main`, every pull request to `main` and on manual start |
| Rollback workflow | [rollback.yml](../../.github/workflows/rollback.yml): manual start with the version to restore |
| Artifact registry | GitHub Container Registry, image `ghcr.io/goldeash/equipment-booking` |
| Hosting | Render web service running the container image, defined in [render.yaml](../../render.yaml); PostgreSQL on Neon |
| Production | https://equipment-booking-56wo.onrender.com |

## Criteria checklist

Example runs: [successful run with deployment](https://github.com/goldeash/equipment-booking/actions/runs/45159104582) and [failed run](https://github.com/goldeash/equipment-booking/actions/runs/45044564506) (the committed OpenAPI document did not match the code, so tests, image and deployment did not start). All runs are listed in the [Actions tab](https://github.com/goldeash/equipment-booking/actions/workflows/ci-cd.yml).

| Requirement | Where it is implemented | How to check |
|---|---|---|
| Pipeline diagram: build, tests, artifact, deploy | [Pipeline](#pipeline) below | Mermaid diagram rendered on GitHub |
| Tool, what is automated and why, artifacts, environments | Sections [What is automated and why](#what-is-automated-and-why), [Artifacts](#artifacts), [Environments](#environments) | Read this document |
| CI: code checks (lint, format) | Job Backend, step "Check formatting and code style" (`dotnet format`); job Frontend, steps "Lint (ESLint)", "Check formatting (Prettier)", "Type check"; job API documentation, step "Lint the OpenAPI document (Redocly CLI)" | Step logs of any run; lint problems appear as annotations on the run page |
| CI: build | Job Backend, step "Build (warnings are errors)"; job Frontend, step "Build" | Step logs |
| CI: tests (unit, integration, end-to-end) | Job Backend, step "Run unit and integration tests with coverage"; job Frontend, steps "Run tests" and "End-to-end tests (Playwright, desktop and mobile)"; job End-to-end tests against the server, step "End-to-end tests with two roles against the API and the database" | Run summary: tables "Backend tests", "Frontend tests", "End-to-end tests", "End-to-end tests against the server" with the number of tests per suite |
| Automatic start: push, pull request, manual | `on:` block of [ci-cd.yml](../../.github/workflows/ci-cd.yml) | Actions tab: event of each run (push, pull_request, workflow_dispatch) |
| Dependency caching | `actions/cache` for NuGet and Playwright, `actions/setup-node` npm cache, Docker layer cache `type=gha` | Step logs "Cache NuGet packages", "Post Cache ..." show cache hits |
| Artifacts | Steps "Upload ..." and "Push the image" | Run page, section Artifacts: `backend-test-results`, `migrations-bundle`, `frontend-dist`, `playwright-report`, `playwright-server-report`; image `ghcr.io/goldeash/equipment-booking` in the repository packages |
| Pipeline fails on build or test errors | Every step without `continue-on-error`; jobs depend on each other with `needs` | [Failed run](https://github.com/goldeash/equipment-booking/actions/runs/45044564506): the Backend job failed, the image and deployment jobs were skipped |
| Clear logs and reports | Named steps; test summary and coverage table written to the job summary | Run summary of the [successful run](https://github.com/goldeash/equipment-booking/actions/runs/45159104582) |
| Deployment errors handled | `needs: [backend, frontend, api-docs, server-e2e]` before the image, smoke test of the container before the push, `tools/ci/render-deploy.sh` polls `/health/ready` until the new version is healthy | Job Container image, step "Check that the container starts and serves the application"; job Deploy to production, step "Deploy the image and wait for the new version" |
| CD: deployment | Job Deploy to production: migrations bundle, Render deploy hook with the image tag | https://equipment-booking-56wo.onrender.com/health/live returns the deployed commit in `version`; the run page shows the environment `production` with its URL |
| Secrets in secure storage, none in code or YAML | GitHub repository and environment secrets, Render environment variables; see [Configuration and secrets](#configuration-and-secrets) | Search the repository: no connection strings, keys or passwords; workflows read `secrets.*` only |
| Static security analysis | Job Backend, step "Check NuGet packages for known vulnerabilities"; job Frontend, step "Audit dependencies for known vulnerabilities" (`npm audit`) | Step logs |
| Maximum, Advanced CD: automatic database migration | Job Deploy to production, step "Apply the database migrations" (EF Core migrations bundle) | Step log lists the applied or already applied migrations |
| Maximum, Advanced CD: rollback | [rollback.yml](../../.github/workflows/rollback.yml), section [Rollback](#rollback) | Actions tab, workflow Rollback, run with an earlier commit SHA; `/health/live` then reports that commit |
| Maximum, Containerization: multi-stage build | [Dockerfile](../../Dockerfile): stages frontend, backend, runtime | Job Container image, build log |
| Maximum, Observability: images tagged with versions | `docker/metadata-action`: tags `sha-<commit>` and `latest`; version in the health endpoint | Package versions in the repository packages; `/health/live` |
| Maximum, Quality gates: coverage above 70% | Job Backend, step "Enforce the coverage minimum of the business logic" | Run summary: "Line coverage of the business logic"; the coverage report in the artifact `backend-test-results` |
| Maximum, Infrastructure as code | [render.yaml](../../render.yaml), section [Infrastructure as code](#infrastructure-as-code) | The Render service is created from this Blueprint and shows "Blueprint managed" |

## Pipeline

```mermaid
flowchart LR
    trigger([push, pull request,<br/>manual start]) --> backend
    trigger --> frontend
    trigger --> docs

    subgraph CI [Continuous integration, every run]
        backend["Backend<br/>format check, build,<br/>OpenAPI check, unit and integration tests,<br/>coverage gate, vulnerability check,<br/>migrations bundle"]
        frontend["Frontend<br/>ESLint, Prettier, type check,<br/>tests, build, e2e tests, npm audit"]
        docs["API documentation<br/>Redocly lint,<br/>reference check"]
    end

    backend --> e2e
    frontend --> e2e
    e2e["End-to-end tests against the server<br/>API with the built application,<br/>demo data, employee and manager"]
    e2e --> image
    backend --> image
    frontend --> image
    docs --> image
    image["Container image<br/>multi-stage Docker build,<br/>container smoke test"]

    subgraph CD [Continuous deployment, main only]
        push["Push image<br/>to GHCR"] --> migrate["Apply database<br/>migrations"] --> deploy["Deploy image<br/>on Render"] --> verify["Wait until the new<br/>version is healthy"]
    end

    image --> push
```

The three CI jobs run in parallel; the end-to-end tests against the server start when the backend and frontend jobs pass. The image is built only when all of them pass, and production is changed only when the image is built; a failing step stops the run and nothing is deployed.

## What is automated and why

| Job | Step | Why |
|---|---|---|
| Backend | `dotnet format --verify-no-changes` | Keeps one code style; the rules are in [.editorconfig](../../.editorconfig) |
| Backend | `dotnet build` in Release | Compiles all projects; warnings are errors (`TreatWarningsAsErrors`), analyzers enforce the code style |
| Backend | Compare `docs/api/schemas/openapi.json` with the build output | The build regenerates the OpenAPI document; a difference means the committed API documentation is outdated |
| Backend | `dotnet test` with coverlet | Runs the domain, application and API integration tests; the integration tests use a separate PostgreSQL test database |
| Backend | Test summary and coverage report | Number of tests per project and the coverage table appear in the job summary |
| Backend | Coverage gate | Fails when the line coverage of the business logic (Domain and Application) is below 70% |
| Backend | `dotnet list package --vulnerable --include-transitive` | Fails on NuGet packages with known vulnerabilities |
| Backend | `dotnet ef migrations bundle` | Builds a self-contained executable with all database migrations, used by the deployment |
| Frontend | `npm ci` | Installs exactly the versions of `package-lock.json` |
| Frontend | ESLint, Prettier, `tsc` | Code quality, formatting and type safety |
| Frontend | Vitest | Component and page tests; the summary shows the number of tests |
| Frontend | Playwright | End-to-end tests of the production build in Chromium on a desktop and a mobile viewport; the summary shows the number of tests, the HTML report is kept as an artifact |
| Frontend | `npm run build` | Production build of the single page application |
| End-to-end tests against the server | Migrations bundle and demo data in the test database, API started with the built application in `wwwroot` | Runs the application as in production, with a password and a signing key created for the run only |
| End-to-end tests against the server | Playwright with two browser contexts | An employee requests an expensive item, the manager approves it in the approval queue, and the open booking page of the employee shows the new status without a reload; catches faults between the pages, the API and the database that tests with a mocked API cannot see |
| Frontend | `npm audit --audit-level=moderate` | Fails on npm packages with known vulnerabilities |
| API documentation | Redocly CLI lint | Validates the OpenAPI document and its examples |
| API documentation | Regenerate the Markdown reference | Fails when `docs/api/reference` does not match the OpenAPI document |
| Container image | Docker Buildx, multi-stage [Dockerfile](../../Dockerfile) | Builds frontend and backend in separate stages and ships only the ASP.NET Core runtime with the published API and the built frontend |
| Container image | Smoke test of the built image | Starts the container, checks that `/health/live` reports the commit SHA and that the web application is served; a container that does not start is never pushed |
| Container image | Push to GitHub Container Registry (`main` only) | Publishes the tested image with the tags `sha-<commit>` and `latest` |
| Deploy | Run the migrations bundle | Brings the production schema to the version of the code before the new image starts |
| Deploy | Render deploy hook with the image tag | Starts the exact image of the commit on Render |
| Deploy | Health check loop | Polls `/health/ready` until it reports the new version as healthy, otherwise the job fails |

Dependencies are cached between runs: NuGet packages with `actions/cache`, npm packages with `actions/setup-node`, Docker layers with the GitHub Actions cache of Buildx.

## Artifacts

| Artifact | Produced by | Kept |
|---|---|---|
| Container image `ghcr.io/goldeash/equipment-booking:sha-<commit>` and `:latest` | Container image job, pushed for `main` | In GitHub Container Registry |
| `migrations-bundle` (executable `efbundle`) | Backend job | 14 days, run artifact |
| `backend-test-results` (TRX test reports, Cobertura coverage, HTML coverage report) | Backend job | 14 days, run artifact |
| `frontend-dist` (static files of the SPA) | Frontend job | 14 days, run artifact |
| `playwright-report` (HTML report, JUnit results, screenshots and traces of failed tests) | Frontend job | 14 days, run artifact |

The image tag is the full commit SHA, and the running application reports the same value in the `version` field of `/health/live` and `/health/ready`, so every deployment can be traced to its commit.

## Environments

| Environment | Where | Database | Configuration |
|---|---|---|---|
| Development | Developer machine: `dotnet run` and `npm run dev` | `equipment_booking_dev` | `appsettings.Local.json` or environment variables (not committed) |
| Test | GitHub Actions runner, backend job | `equipment_booking_test`, rebuilt by the integration tests on every run | Repository secrets |
| Production | Render web service from the container image | `equipment_booking_prod` | Environment variables of the Render service and the GitHub environment `production` |

The integration tests rebuild the schema of the test database and the end-to-end tests against the server load the demo data into it, so these jobs never run at the same time (`concurrency: test-database`). When several runs wait for the database, GitHub keeps only the newest one waiting and marks the older waiting run as cancelled. Deployments never overlap either (`concurrency: production`).

## Configuration and secrets

No secret is stored in the repository or in the workflow files. The workflows read them from GitHub Secrets; the running container reads its settings from the environment variables of the Render service.

| Name | Stored in | Used for |
|---|---|---|
| `TEST_DB_OWNER_CONNECTION` | Repository secret | Owner connection of the test database: the integration tests rebuild the schema |
| `TEST_DB_APP_CONNECTION` | Repository secret | Connection of the API login `eb_api` to the test database |
| `PRODUCTION_DB_MIGRATION_CONNECTION` | Secret of the environment `production` | Owner connection of the production database for the migrations bundle |
| `RENDER_DEPLOY_HOOK_URL` | Secret of the environment `production` | Deploy hook of the Render service |
| `PRODUCTION_URL` | Repository variable | Public address, used for the health checks and shown on the deployment; the deploy job runs only when it is set |
| `ConnectionStrings__Default` | Render environment variable | Connection of the API login `eb_api` (member of `app_write`, never the owner) |
| `Jwt__SigningKey` | Render environment variable | Signing key of the access tokens, only used in production |
| `Hosting__BehindProxy` | Render environment variable | `true`: client address and scheme come from the forwarded headers of the Render proxy |
| `PORT` | Render environment variable | `8080`, the port the container listens on |

The image itself sets `ASPNETCORE_HTTP_PORTS=8080` and `Hosting__Version` (the commit SHA), and runs as a non-root user. The package in GitHub Container Registry is public, so Render pulls the image without registry credentials.

## Infrastructure as code

The Render service is described in [render.yaml](../../render.yaml), a Render Blueprint: service type, container image, free plan, region Frankfurt (next to the Neon database), health check path `/health/live`, and the names of the environment variables. Values of secrets are marked `sync: false`, so they are entered once in the Render dashboard and never stored in the repository. Changes of the service configuration are made in this file and reviewed like code.

## Deployment

1. The migrations bundle applies pending migrations to the production database. Migrations run before the new image starts, so the new code always finds its schema.
2. The deploy hook asks Render to run the image of the commit (`imgURL` parameter). Render starts the new container and checks the health check path `/health/live` set in `render.yaml`; the previous container keeps serving until the new one is healthy.
3. The pipeline polls `/health/ready`, which also checks the database, until the `version` field equals the commit SHA. If this does not happen within 15 minutes, the job fails and the run is marked as failed.

The free Render instance stops after 15 minutes without requests and starts again on the next request, which takes about a minute. The pipeline waits for that start.

## Rollback

Run the workflow **Rollback** (Actions, Rollback, Run workflow) with the full commit SHA of an earlier version. It signs in to the registry, checks that the image `sha-<commit>` exists, deploys it with the same deploy hook and waits until `/health/ready` reports that version.

Database migrations are not reverted by a rollback: the earlier version runs on the current schema. A migration that would break the previous version (for example, removing a column the previous version still reads) is therefore split into two releases: first the code stops using the column, then a later migration removes it.

## Quality gates and security

- A run fails on any formatting or lint error, compiler warning, failed test, coverage below 70%, vulnerable package, invalid OpenAPI document or outdated generated documentation.
- The image is published and deployed only after all checks of the same commit have passed and the container has started in the smoke test.
- Secrets live only in GitHub Secrets and in the Render environment; jobs get only the permissions they need (`contents: read`, `packages: write` only for the image job).
- Pull requests from forks get no secrets, so they run the checks without the database tests and never deploy.

## Run the checks locally

From the repository root, with the test database variables set as in the [README](../../README.md#tests):

```bash
cd backend
dotnet format EquipmentBooking.slnx --verify-no-changes
dotnet build EquipmentBooking.slnx --configuration Release
dotnet test --solution EquipmentBooking.slnx --configuration Release --report-xunit-trx --coverlet --coverlet-output-format cobertura --coverlet-include "[EquipmentBooking.Domain]*" --coverlet-include "[EquipmentBooking.Application]*"
```

```bash
cd frontend
npm ci
npm run lint
npm run format:check
npm run typecheck
npm test
npm run build
```

```bash
npx @redocly/cli@2.82.0 lint
node tools/openapi/generate-reference.mjs
```

## Limitations

- Production runs on the free Render instance (512 MB memory, shared CPU), which sleeps after 15 minutes without requests; the first request after a pause takes about a minute.
- The three databases are separate databases on one Neon branch and share the login roles of the branch (`eb_api`, `eb_readonly`).
- There is no separate staging environment: pull requests are verified by the CI jobs, and production is the only deployed environment.
- Branch protection rules are not used, because the project has a single developer who commits to `main`; the pipeline still blocks deployment of any commit that fails a check.
