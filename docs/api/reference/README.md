<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# API reference

Equipment Booking API 1.2.1. Base path `/api/v1`; every operation below lists its parameters, request and response examples, status codes and error codes. Models are described in [models.md](models.md).

| Resource | Description | Operations |
|---|---|---|
| [Approval assessments](approval-assessments.md) | Decision log of the approval route with the result and compared values of every policy check. | 1 |
| [Approval queue](approval-queue.md) | Requests of the manager's department that were routed for a manual decision. | 1 |
| [Assistant](assistant.md) | AI assistant that finds equipment from a request in ordinary language with read only catalogue tools; usage metrics for administrators. | 2 |
| [Authentication](authentication.md) | Sign in with e-mail and password, refresh the session with the refresh token cookie and sign out. | 3 |
| [Bookings](bookings.md) | Requests for an item for a date range: create, view, change dates, cancel, decide, issue and return. | 8 |
| [Categories](categories.md) | Equipment categories with loan limits, usage guidelines and approval switches. | 3 |
| [Equipment](equipment.md) | Catalogue search, item details, booked periods and item history; administrators manage items. | 7 |
| [Loans](loans.md) | Loans for administrators: ready to issue, issued and overdue. | 1 |
| [Maintenance](maintenance.md) | Maintenance records of an item; out of service periods block bookings. | 2 |
| [Current user](current-user.md) | Profile, own bookings and in-app notifications of the signed in user. | 7 |
| [Reference data](reference-data.md) | Locations, departments, features, item conditions and maintenance types. | 8 |
| [Settings](settings.md) | Organisation wide approval settings: low value threshold, automatic approval, retention and return time. | 2 |
| [Users](users.md) | User accounts, roles, departments and passwords, managed by administrators. | 4 |
