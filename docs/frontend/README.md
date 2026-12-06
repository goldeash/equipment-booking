# Frontend

Single page application built with React 19, TypeScript and Vite. It talks only to the REST API under `/api/v1`.

## Architecture

```mermaid
flowchart TB
    subgraph app["app"]
        main["main.tsx: initialise session handlers"]
        providers["App: Mantine, dates, notifications, TanStack Query"]
        router["router: lazy routes, role guards"]
        layout["AppLayout: header, role based navigation, privacy notice"]
    end
    subgraph features["features"]
        auth["auth: session store, sign in, guards"]
        catalogue["catalogue: search, item card"]
        booking["booking: form, my bookings, details"]
        approvals["approvals: queue, decision"]
        loans["loans: issue and return"]
        admin["admin: equipment, categories, users, settings, decision log"]
        notifications["notifications"]
        assistant["assistant: chat, metrics"]
    end
    subgraph shared["shared"]
        client["api: fetch client, endpoints, types"]
        ui["ui: page header, query state, status badges"]
        lib["lib: formatting, notifications, logger"]
    end
    api[("REST API /api/v1")]

    main --> providers --> router --> layout --> features
    features --> shared
    client --> api
    auth -. "token in memory, refresh on 401" .-> client
```

| Layer | Content |
|---|---|
| `app` | Providers, router with lazy loaded pages, layout and navigation by role |
| `features` | One folder per business area with its pages, forms and hooks |
| `pages` | Pages without business logic (errors, privacy notice) |
| `shared/api` | Typed `fetch` client, endpoint functions and API types |
| `shared/ui`, `shared/lib` | Reusable components and helpers |

## Routes

Every page after sign in is loaded on demand. All routes except sign in require a session; the role column lists who may open a page, and the navigation shows each user only the pages of the own role.

| Route | Page | Roles | Main API calls |
|---|---|---|---|
| `/sign-in` | Sign in | everyone | `POST /auth/sessions` |
| `/` | Equipment catalogue with search, filters and sorting | employee, manager, administrator | `GET /equipment`, reference lists |
| `/equipment/:id` | Item card with booked periods and booking form | employee, manager, administrator | `GET /equipment/{id}`, `GET /equipment/{id}/booked-periods`, `POST /bookings` |
| `/assistant` | AI assistant: chat that finds equipment from a request in ordinary language | employee, manager, administrator | `POST /assistant/replies` |
| `/bookings` | My bookings | employee, manager, administrator | `GET /me/bookings` |
| `/bookings/:id` | Booking details, change of dates, cancellation | employee, manager, administrator | `GET /bookings/{id}`, `PATCH /bookings/{id}`, `POST /bookings/{id}/cancellation` |
| `/notifications` | Notifications | employee, manager, administrator | `GET /me/notifications`, `PUT /me/notifications/{id}/read-state` |
| `/privacy` | Privacy notice | employee, manager, administrator | none, the text is part of the application |
| `/approval-queue` | Approval queue of the department | manager | `GET /approval-queue` |
| `/approval-queue/:id` | Decision on a routed request with return history | manager | `GET /bookings/{id}`, `GET /bookings/{id}/requester-history`, `POST /bookings/{id}/decisions` |
| `/loans` | Loans to issue, on loan and overdue; issue and return | administrator | `GET /loans`, `POST /bookings/{id}/loan`, `PUT /bookings/{id}/loan/return` |
| `/admin/equipment` | Equipment, maintenance and item history | administrator | `/equipment`, `/equipment/{id}/maintenance-records`, `/equipment/{id}/history` |
| `/admin/categories` | Categories | administrator | `/categories` |
| `/admin/users` | Users and roles | administrator | `/users` |
| `/admin/decision-log` | Decision log of the approval route | administrator | `GET /approval-assessments` |
| `/admin/assistant` | Usage metrics of the assistant | administrator | `GET /assistant/metrics` |
| `/admin/settings` | Approval and retention settings | administrator | `GET /settings/approval`, `PUT /settings/approval` |
| any other path | Not found page | employee, manager, administrator | |

## Approach

- Component based architecture with a feature based folder structure; pages compose feature components, components never call `fetch` directly.
- Server state with TanStack Query (caching, loading and error states, invalidation after mutations); an open booking page refreshes its status every 15 seconds and when the tab gets focus again until the booking reaches a final status (declined, cancelled, returned), and my bookings and the approval queue refresh every 30 seconds, so a decision of the manager appears without a reload; global client state with Zustand (session: user and access token); local state with React state and react-hook-form.
- Forms use react-hook-form with zod schemas; server validation errors (`errors` in problem details) are shown next to the fields.
- At the first sign in the layout shows the privacy notice as a dialog that the user acknowledges (`PUT /me/privacy-notice-acknowledgement`); later it is available at `/privacy`.
- Every route except sign in is protected by `RequireAuth`; administrator and manager pages also by `RequireRole`. Pages are code split with lazy routes.
- Errors: the router error boundary shows the 404, 403 and 500 pages; a `404` or `403` from the API on a detail page shows "Not found" or "Access denied" without retry, other failed queries show an alert with retry; failed mutations show a toast; `401` triggers one token refresh and then sign out. Irreversible actions such as retiring an item ask for confirmation.
- Loading: skeletons for every list and detail.
- Styles: Mantine theme tokens and style props, the Mantine PostCSS preset and one global stylesheet (`src/styles/global.css`) for the focus outline; no CSS files per component and no ad hoc inline styles.
- Responsive: Mantine grid and AppShell; the navigation collapses into a burger menu and the catalogue switches from a table to cards on small screens.
- Themes: light and dark theme; the first visit follows the operating system setting, the switch in the header keeps the choice in the browser, and a small script in `index.html` applies it before the first paint.
- Accessibility: semantic Mantine components, labelled controls and icon buttons (`aria-label`), keyboard navigation of menus, dialogs and date pickers, visible focus outline, colour is never the only carrier of information (every status badge has a text label).

## API usage

The client (`src/shared/api/httpClient.ts`) adds `Authorization: Bearer <token>`, sends JSON, normalises errors to `ApiError` with the problem details `code`, and refreshes the session once on `401`. The access token lives only in memory; the refresh token is an HttpOnly cookie that scripts cannot read. In development Vite proxies `/api` to `http://localhost:5186`, so the SPA and the API share one origin.

```ts
// Search the catalogue for items free on given dates
const page = await catalogueApi.search({ q: 'camera', availableFrom: '2026-11-20', availableTo: '2026-11-22', page: 1 })

// Request an item; a 409 with code "booking.overlap" lists the conflicting periods
const booking = await bookingsApi.create({ equipmentItemId: 46, startDate: '2026-11-20', endDate: '2026-11-22', purpose: 'Client interview' })
```

| Area | Endpoints |
|---|---|
| Session | `POST /auth/sessions`, `POST /auth/sessions/refresh`, `DELETE /auth/sessions/current`, `GET /me` |
| Catalogue | `GET /equipment`, `GET /equipment/{id}`, `GET /equipment/{id}/booked-periods` |
| Bookings | `POST /bookings`, `GET /me/bookings`, `GET /bookings/{id}`, `PATCH /bookings/{id}`, `POST /bookings/{id}/cancellation` |
| Manager | `GET /approval-queue`, `POST /bookings/{id}/decisions`, `GET /bookings/{id}/requester-history` |
| Administrator | `GET /loans`, `POST /bookings/{id}/loan`, `PUT /bookings/{id}/loan/return`, equipment, categories, users, settings, maintenance records, decision log |

Errors arrive as problem details and are shown to the user by `detail`; the client branches on `code`. For example, a request for dates that are already taken:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is already booked for some of the selected dates.",
  "instance": "/api/v1/bookings",
  "code": "booking.overlap",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736",
  "conflictingPeriods": [{ "startDate": "2026-11-20", "endDate": "2026-11-21" }]
}
```

The booking form shows `detail` under the date field and lists `conflictingPeriods` as "Already booked".

The full specification is `docs/api/schemas/openapi.json` and the API documentation with guides and reference is in [docs/api](../api/README.md); the interactive reference is served by the API at `/docs`.

## User flows

```mermaid
flowchart LR
    signIn["Sign in"] --> privacy["Privacy notice (first sign in)"] --> catalogue["Catalogue"]
    catalogue --> card["Item card"] --> form["Booking form: dates, purpose, confirm"] --> details["Booking details"]
    details -->|"routed"| queue["Manager: approval queue"] --> decision["Approve or decline with comment"] --> notification["Employee notification"]
    details -->|"approved"| loans["Administrator: loans, issue"] --> returned["Record return and condition"]
```

| Role | Main flow |
|---|---|
| Employee | Catalogue, filter by dates, item card, request, follow the status in My bookings and Notifications, change dates or cancel |
| Department manager | Approval queue, open a request, see reasons and return history, approve or decline with a comment |
| Administrator | Loans ready to issue, issue, record return with condition; manage equipment, maintenance, categories, users and settings; review the decision log |

## Technology choices

| Choice | Reason |
|---|---|
| React with TypeScript | Large ecosystem of components for calendars, forms and tables; types catch API contract errors early |
| Vite | Fast development server with an API proxy and an optimised production build |
| Mantine | Free (MIT) component library with date range pickers, notifications and an accessible AppShell; no paid components needed |
| TanStack Query | Caching and request state without hand written reducers |
| Zustand | Small global store for the session; the access token never touches local storage |
| react-hook-form and zod | Controlled forms with declarative validation that mirrors the API rules |
| Own `fetch` client | Central place for tokens, refresh and error normalisation without an extra HTTP dependency |
| Vitest, Testing Library, MSW | Unit tests and integration tests of components against a mocked API |
| Playwright | End-to-end tests of the built application in a real browser, on a desktop and a mobile viewport |

## Tests

```bash
npm ci
npm test
npm run test:coverage
```

| Test | Type |
|---|---|
| `shared/api/httpClient.test.ts` | Unit: URL building, problem details, single refresh and retry, network errors |
| `features/auth/auth.test.tsx` | Unit: role guard, single flight token refresh, sign out on rejected refresh |
| `features/booking/bookingSchema.test.ts` | Unit: booking form validation rules |
| `shared/lib/format.test.ts` | Unit: formatting helpers |
| `features/booking/bookedPeriods.test.ts` | Unit: taken days, ranges that span taken periods, the booking's own period |
| `features/booking/BookingForm.test.tsx` | Integration with MSW: validation message, overlap conflict from the API, no request for a range over taken days, navigation after success |
| `shared/ui/QueryState.test.tsx` | Unit: not found and access denied without retry, retry for server errors |
| `features/assistant/AssistantPage.test.tsx` | Integration with MSW: sending, history sent with follow-ups, item links with dates, 503 message and retry, new conversation, Markdown without HTML injection |
| `features/booking/BookingDetailsPage.test.tsx` | Integration with MSW: a status changed on the server appears without a reload when the tab gets focus; refresh stops in final statuses |
| `features/catalogue/CataloguePage.test.tsx` | Integration with MSW: list with statuses including items without free dates, keyword sent to the API and filtered result |

End-to-end tests run the production build (`vite build` and `vite preview`) in Chromium with a desktop and a mobile (Pixel 7) viewport. The API is answered inside the browser by `e2e/support/mockApi.ts`, so the tests need no backend, no database and no secrets, and never change real data. The first run downloads the browser:

```bash
npx playwright install chromium
npm run test:e2e
```

| End-to-end test | Scenario |
|---|---|
| `e2e/sign-in-and-search.spec.ts` | Opening the application redirects to sign in; a wrong password shows the error; sign in, the catalogue lists the items, a keyword search narrows the list, the item card opens |
| `e2e/request-equipment.spec.ts` | Sign in, open an item with dates chosen in the catalogue, an empty purpose is rejected without a request, the request is sent with the chosen dates and purpose, the booking page shows the request with the status Requested |

One end-to-end test runs against the real API and a database with the demo data (`playwright.server.config.ts`, folder `e2e-server`); the API serves the built application from `wwwroot`, as in production. It needs a running API and the password of the demo accounts, and it creates a booking and a decision in that database, so it runs in CI against the test database:

```bash
EB_E2E_URL=http://localhost:8080 EB_E2E_PASSWORD=... npm run test:e2e:server
```

| End-to-end test | Scenario |
|---|---|
| `e2e-server/role-flow.spec.ts` | The employee requests the most valuable item free on two days; the request is routed to the manager; the manager finds it in the approval queue and approves it with a comment; the booking page that the employee opened before the decision shows Approved and the comment without a reload; my bookings lists the booking |

The HTML report is written to `playwright-report`; in CI it is kept as the run artifact `playwright-report`, with screenshots and traces of failed tests.

Quality checks: `npm run lint` (ESLint with typescript-eslint and React hooks rules), `npm run format:check` (Prettier), `npm run typecheck`.
