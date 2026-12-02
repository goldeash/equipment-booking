# Equipment Booking API documentation

Documentation for developers who integrate with the REST API of the Equipment Booking system: employees search shared equipment and request it for date ranges, department managers decide routed requests, administrators issue and receive items and manage the catalogue.

| You want to | Read |
|---|---|
| Make the first call in five minutes | [Getting started](guides/getting-started.md) |
| Book an item from sign in to return, step by step | [Tutorial: book equipment](tutorials/book-equipment.md) |
| Run the same workflow from Visual Studio or VS Code | [examples/booking-workflow.http](examples/booking-workflow.http) |
| Look up an endpoint, its parameters, examples and error codes | [API reference](reference/README.md) and [models](reference/models.md) |
| Understand sign in, tokens and roles | [Authentication and authorisation](guides/authentication.md) |
| Handle errors correctly | [Errors](guides/errors.md) |
| Understand bookings, statuses and the approval route | [Concepts](guides/concepts.md) |
| See how the API fits into the system | [Architecture](guides/architecture.md) |
| Page, filter and sort lists | [Pagination, filtering and sorting](guides/pagination-filtering-sorting.md) |
| Stay within the request limits | [Rate limits](guides/rate-limits.md) |
| Retry safely and avoid lost updates | [Idempotency and concurrency](guides/idempotency-and-concurrency.md) |
| Write a robust client | [Best practices](guides/best-practices.md) |
| Know how versions change | [Versioning](guides/versioning.md) and [changelog](changelog.md) |

## Specification and interactive reference

- **OpenAPI 3.1 specification:** [schemas/openapi.json](schemas/openapi.json). It is generated from the code at every build, so it always matches the API, and it is checked with [Redocly CLI](https://redocly.com/docs/cli/) against the recommended ruleset; the examples are validated against their schemas.
- **Interactive reference:** a running API serves the reference with request forms at `/docs` (Scalar) and the specification at `/openapi/v1.json`. Deployed: https://equipment-booking-56wo.onrender.com/docs. Locally: http://localhost:5186/docs after `dotnet run --project backend/src/EquipmentBooking.Api --launch-profile http`. Sign in through `POST /api/v1/auth/sessions`, copy `accessToken` and paste it into the bearer authentication of the reference to try protected endpoints.
- **Markdown reference:** [reference](reference/README.md), generated from the specification; readable directly on GitHub.

## Folder structure

```
docs/api/
  README.md          this index and the documentation approach
  changelog.md       release notes
  guides/            concepts, authentication, errors, pagination, rate limits, versioning and more
  tutorials/         step by step integration tutorial
  examples/          runnable HTTP requests
  reference/         endpoint and model reference generated from the specification
  schemas/           OpenAPI specification (openapi.json)
```

## Documentation approach

| Topic | Approach |
|---|---|
| Standard | OpenAPI 3.1, JSON Schema 2020-12 for models, RFC 9457 problem details for errors, RFC 6750 bearer tokens |
| Source of truth | The code. ASP.NET Core generates the specification at build time from the controllers, the XML documentation comments of controllers and models, and document transformers (`backend/src/EquipmentBooking.Api/Common/OpenApi`) that add security, error responses with their codes and examples. Examples are real C# objects of the API models, serialised with the API JSON settings, so they cannot drift from the models |
| Completeness checks | An integration test compares the committed specification with the document served by the running API and checks that every operation documents its security and error responses. The document generation fails when an operation declares an error status that has no documented error code, or when the error catalogue names an unknown operation. Redocly CLI lints the specification and validates every example against its schema |
| Reference | The Markdown reference is generated from the specification by `tools/openapi/generate-reference.mjs`, so it is never edited by hand |
| Guides | Written by hand, every request in the tutorial and in `examples/` was run against the API |
| Naming | Resources are plural nouns in kebab case (`/maintenance-records`), actions on a resource are sub resources (`/bookings/{id}/cancellation`, `/bookings/{id}/loan`); JSON properties and query parameters are camelCase; codes of statuses, roles and errors are snake case with a dot between area and error (`booking.overlap`); dates are ISO 8601 (`2026-12-01`), times UTC with offset |
| Formatting | Markdown with one H1 per page, tables for parameters and codes, fenced code blocks with a language, Mermaid for diagrams (rendered by GitHub) |
| Versioning | Major version in the URL (`/api/v1`), semantic version of the document in `info.version`, changes recorded in the [changelog](changelog.md); see [versioning](guides/versioning.md) |

Commands to keep the documentation current (from the repository root):

```bash
dotnet build backend/EquipmentBooking.slnx
```

```bash
npx @redocly/cli@2.82.0 lint
```

```bash
node tools/openapi/generate-reference.mjs
```

The build writes `docs/api/schemas/openapi.json`, the lint uses `redocly.yaml` in the repository root, the generator rewrites `docs/api/reference`.

### Known gaps and limitations

- The server entry of the specification is relative (`/`), so the document describes the host that serves it: https://equipment-booking-56wo.onrender.com in production, http://localhost:5186 locally. The first request after 15 minutes without traffic takes up to a minute, because the free hosting instance sleeps.
- The AI features depend on an external language model provider. Without it, or when its free tier limits are reached, `POST /api/v1/assistant/replies` answers `503 assistant.unavailable` and routine requests are routed to a manager with the reason `assistant_unavailable`; see [docs/assistant](../assistant/README.md).
- The internal endpoint that triggers background jobs (`POST /internal/jobs/{name}/runs`) is excluded from the public specification on purpose; it is protected by a secret header and used only by the operator of the system.
- There is no mock server. Instead, the backend integration tests run every documented workflow against a real database, and a contract test checks that the committed specification is identical to the one the running API serves.
