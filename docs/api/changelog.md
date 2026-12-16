# Changelog

All notable changes of the Equipment Booking API. Versions follow [versioning](guides/versioning.md): the major version is part of the URL, the document version is `info.version` of the specification.

## 1.3.8 (2026-12-16)

### Documentation

- The examples of items use the inventory number that the item has in the demo data (Canon EOS R50, `EQ-CAM-005`).

## 1.3.7 (2026-12-13)

### Behaviour

- `POST /api/v1/assistant/replies`: when the server replaces a row of a Markdown table that claims wrong free dates, the replacement stays a table row with the same number of cells.

## 1.3.6 (2026-12-13)

### Behaviour

- `POST /api/v1/assistant/replies`: inventory numbers that the answer writes without brackets ("Canon EOS R50 **EQ-CAM-005**") are put in brackets before the check, so the names and dates of these items are checked as well. A number that the answer refers to as "the item" is not a wrong name.

## 1.3.5 (2026-12-13)

### Behaviour

- `POST /api/v1/assistant/replies`: a line of the answer is checked clause by clause, so free dates next to a "not free" statement are checked as well; a date on which the answer calls an item taken must be taken; an answer that names items only as taken and says that nothing is free is compared with the last dated search like an answer that names no item.

## 1.3.4 (2026-12-06)

### Behaviour

- `POST /api/v1/assistant/replies`: dates written in words ("12 Jan 2027", "11-15 Jan", "7 декабря", "2026-12-08 & 09") are read like ISO dates, so every claimed free date is checked against the booked periods. A longest loan that the answer states for a category must be the longest loan of that category; a line that the model does not correct is replaced with the longest loans from the database.

## 1.3.3 (2026-12-06)

### Behaviour

- `POST /api/v1/assistant/replies`: an answer that names no item and says that nothing is free is checked against the last search with dates. When that search returned free items, or when the dates of the question were not searched, the answer is sent back to the model; an answer that still says that nothing is free although free items were found is replaced with those items.

## 1.3.2 (2026-12-05)

### Behaviour

- `POST /api/v1/assistant/replies`: every date that the answer claims an item to be free on is checked against the booked periods, also when no search with dates was made ("free from 2026-12-05 for 7 days", "free 2026-12-07 to 2026-12-09", "free today"). A line with wrong dates that the model does not correct is replaced with the free periods of the item from the catalogue. When the employee disputes an answer and the model calls no tool, the answer is sent back to the model to check again.

## 1.3.1 (2026-12-05)

### Behaviour

- `POST /api/v1/assistant/replies`: Markdown links and bold marks around inventory numbers are removed before the answer check, so every inventory number is checked. An item that the answer itself calls taken, or offers for other dates such as a shorter period within a long request, is no longer flagged; neither is any item when the searched range is longer than the longest loan of its category, because such a range cannot be booked at all. The answer must not repeat an e-mail address or a personal name from the question. When the server replaces an answer that still offers taken items, it also names those items, and it uses the date range that was checked even when a failed correction round searched other dates; `availableFrom` and `availableTo` report that range.

## 1.3.0 (2026-12-04)

### Behaviour

- `POST /api/v1/assistant/replies`: the server checks every drafted answer against the catalogue before it is returned. Item names must match their inventory numbers, named items must have been looked up during the answer, items offered for a searched date range must be free in it, the answer must be in the language of the question, and it must not state that a following booking starts on the last day of the previous one. A draft that fails is sent back to the model once with the problems; names that are still wrong are replaced with the names from the database, and an answer that still offers taken items is replaced with the items of the search that are free in the whole range.
- A short rate limit of the provider (a requested wait of at most 3 seconds) is waited out on the same model instead of moving to the next one.
- The assistant can search with every filter of the catalogue (location and features as well), sort by value, earliest free day or longest free run, and page through all matches; free days are computed by the server.

### Models

- `AssistantMetricsResponse`: new fields `correctedAnswers` and `unresolvedAnswers`.

## 1.2.1 (2026-12-03)

### Behaviour

- `POST /api/v1/assistant/replies`: `items` now lists the existing catalogue items whose inventory numbers the reply names, in the order of the text. An item named again in a follow-up question is linked without a new tool call; an inventory number that does not exist is not linked.

## 1.2.0 (2026-12-02)

### Endpoints

- `POST /api/v1/assistant/replies`: AI assistant that finds equipment from a request in ordinary language. It calls read only catalogue tools and returns the reply with the items it looked up and the searched dates. Limited to 10 messages per minute and user.
- `GET /api/v1/assistant/metrics`: usage metrics of the assistant for administrators.

### Behaviour

- The purpose check of the approval route uses a language model when one is configured: a routine request for a low value item whose purpose matches the usage guidelines of the category is approved automatically (decision source `ai_assistant`); otherwise it is routed to the manager with the reason `purpose_not_confirmed`. Without a model, or when the model is unavailable, the reason stays `assistant_unavailable`.
- New error code `assistant.unavailable` with HTTP status 503.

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
