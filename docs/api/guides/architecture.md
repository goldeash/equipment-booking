# Architecture

## System context

```mermaid
flowchart LR
    employee([Employee])
    manager([Department manager])
    admin([Administrator])
    spa["Web application<br>React SPA"]
    api["Equipment Booking API<br>ASP.NET Core, /api/v1"]
    db[("PostgreSQL<br>schema app")]
    llm["Language model provider<br>(planned)"]
    mail["E-mail service<br>(planned)"]
    operator([Operator])

    employee --> spa
    manager --> spa
    admin --> spa
    spa -- "HTTPS, JSON, bearer token" --> api
    api -- "EF Core, login eb_api" --> db
    api -. "purpose check" .-> llm
    api -. "notification outbox" .-> mail
    operator -- "POST /internal/jobs/{name}/runs<br>X-Job-Key" --> api
```

The web application is the main client, but any HTTP client can use the API with the same rules. The database is never accessed by clients directly. The language model and the e-mail service are integration points that exist in the code but are not connected in this version.

## Request flow

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant M as Middleware
    participant K as Controller
    participant S as Application service
    participant D as Domain model
    participant DB as PostgreSQL
    C->>M: POST /api/v1/bookings + bearer token
    M->>M: correlation id, request log, security headers, rate limit, JWT validation, role policy
    M->>K: authenticated request
    K->>S: BookingService.CreateAsync(request)
    S->>S: validate the request (FluentValidation)
    S->>DB: begin transaction, lock the item row
    S->>D: Booking.Request(...) checks the business rules
    S->>DB: insert booking (exclusion constraint and triggers check overlaps)
    S->>S: approval route: policy checks, purpose check
    S->>DB: insert assessment, check results and decision, then commit with the deferred consistency checks
    S-->>K: BookingDetails
    K-->>C: 201 Created, JSON
    Note over M,C: any exception becomes RFC 9457 problem details with a stable code
```

## Components and dependencies

```mermaid
flowchart TB
    subgraph api["EquipmentBooking.Api"]
        controllers["Controllers"]
        pipeline["Middleware: correlation id, security headers,<br>rate limiting, authentication, problem details"]
        openapi["OpenAPI document and Scalar reference"]
    end
    subgraph application["EquipmentBooking.Application"]
        services["Use case services"]
        validators["Validators"]
        route["Approval route and policy checks"]
        ports["Ports: database, current user, tokens,<br>password hashing, purpose assessor, e-mail"]
    end
    subgraph domain["EquipmentBooking.Domain"]
        entities["Entities and business rules"]
    end
    subgraph infrastructure["EquipmentBooking.Infrastructure"]
        persistence["EF Core context, migrations, SQL rules"]
        security["Tokens and password hashing"]
        jobs["Daily jobs"]
        assessor["Purpose assessor (assistant not connected)"]
    end
    db[("PostgreSQL")]

    controllers --> services
    pipeline --> controllers
    services --> validators
    services --> route
    services --> entities
    services --> ports
    persistence -. implements .-> ports
    security -. implements .-> ports
    assessor -. implements .-> ports
    jobs --> services
    persistence --> db
```

Dependencies point inwards: the domain depends on nothing, the application depends only on the domain and defines ports, the infrastructure implements the ports, and the API composes everything at start up.

| Layer | Project | Responsibility |
|---|---|---|
| Presentation | `EquipmentBooking.Api` | Controllers, routing, authentication, authorisation policies, rate limiting, problem details, OpenAPI document |
| Application | `EquipmentBooking.Application` | Use cases, validation, approval route, queries, contracts (the request and response models of this documentation) |
| Domain | `EquipmentBooking.Domain` | Entities and business rules: booking state machine, decisions, loans, items, settings |
| Infrastructure | `EquipmentBooking.Infrastructure` | EF Core persistence, migrations and SQL rules, tokens, password hashing, background jobs |

## Modules and resources

| Module | Resources | Main roles |
|---|---|---|
| Identity and access | sessions, current user, users | everyone; users: administrator |
| Catalogue | equipment, booked periods, item history, categories, locations, features, item conditions | everyone reads; administrator writes |
| Booking workflow | bookings, decisions, approval queue | employee, manager |
| Approval route | approval assessments, settings | administrator |
| Loans and maintenance | loans, issue and return, maintenance records, maintenance types | administrator |
| Notifications | notifications, unread count | everyone |

## Request and response lifecycle

| Stage | What happens | Visible to the client |
|---|---|---|
| Correlation | A correlation id is read from `X-Correlation-ID` or created | `X-Correlation-ID` response header, `traceId` in errors |
| Rate limit | Fixed window per client IP address | `429 request.rate_limited` |
| Authentication | JWT signature, issuer, audience and lifetime | `401 auth.unauthorized` |
| Authorisation | Signed in user by default; role policies for managers and administrators | `403 access.forbidden` |
| Validation | Body and query rules | `400 validation.failed` with `errors` |
| Business rules | Domain model and database constraints | `409` or `422` with a specific code |
| Response | JSON with camelCase properties; dates `YYYY-MM-DD`; times UTC with offset | |
| Logging | Structured JSON logs with method, path, status, duration and correlation id; no personal data, purposes or tokens | |
