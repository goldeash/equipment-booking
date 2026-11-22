# Changelog

All notable changes of the Equipment Booking API. Versions follow [versioning](guides/versioning.md): the major version is part of the URL, the document version is `info.version` of the specification.

## 1.1.0 (2026-11-22)

### Behaviour

- New item status `no_free_dates` in the catalogue and on the item: bookings, loans and maintenance take every day of the next 120 days, so the item cannot be booked. Such items are listed after all other items in every sort order. Clients that do not know the value show it as unavailable ([versioning](guides/versioning.md)).

## 1.0.0 (2026-11-22)

First documented release of `/api/v1`.

### Endpoints

- Authentication: sign in, refresh with rotation of the refresh token cookie, sign out.
- Current user: profile, privacy notice acknowledgement, own bookings, notifications with unread count and read state.
- Equipment: catalogue search with keyword, category, location, features, availability and sorting; item details; booked periods; item history; creation, change and retirement of items.
- Bookings: request, details, change of dates, cancellation, manager decision, requester return history, issue and return.
- Approval queue and decision log with the result and compared values of every policy check.
- Loans, maintenance records, categories, locations, departments, features, item conditions, maintenance types, approval settings and users.

### Behaviour

- Overlapping bookings are rejected with `409 booking.overlap` and the conflicting periods, also for simultaneous requests.
- An item with an overdue loan cannot be booked until it is returned (`422 booking.item_overdue`); its booked periods show an `overdue` period without end date.
- A cancelled booking reports why in `cancellation` (`by_requester`, `maintenance`, `request_expired`, `not_collected`).
- Requests not decided by the end of their start date and approved bookings not collected by the end of their period are cancelled automatically.
- A manager cannot decide an own request (`422 booking.own_request`); such requests are not shown in the manager's queue.
- An administrator who tries to deactivate the own account or remove the own administrator role gets `422 user.self_change_not_allowed`.
- JSON numbers are strict: numeric properties must be sent as numbers, not as strings.

### Documentation

- OpenAPI 3.1 specification with security schemes, every error response with its codes and examples, examples of every model, descriptions of every property and query parameter; validated with Redocly CLI.
- Getting started, tutorial, runnable HTTP examples, guides on authentication, errors, concepts, architecture, pagination, rate limits, idempotency and concurrency, versioning and best practices; Markdown reference generated from the specification.
