# Idempotency and concurrency

## Which requests are safe to repeat

| Method | Endpoints | Repeating the request |
|---|---|---|
| `GET` | all | Safe, no changes |
| `PUT` | settings, item, category, user, password, read state of notifications, privacy notice | Idempotent: the second request sets the same state again |
| `DELETE` | `/auth/sessions/current` | Idempotent: always `204` |
| `PUT` | `/bookings/{id}/loan/return` | Not repeatable: the second request answers `422 booking.invalid_transition` because the booking is already returned |
| `PATCH` | `/bookings/{id}` | Repeating with the same dates routes the booking again and supersedes the current decision |
| `POST` | `/bookings` | Not idempotent: a second request is a new booking. For the same item and dates it is rejected with `409 booking.overlap` because the first booking blocks the dates |
| `POST` | `/bookings/{id}/cancellation`, `/loan`, `/equipment/{id}/retirement` | Not repeatable: the second request answers `422 booking.invalid_transition` or `422 equipment.retired` |
| `POST` | `/bookings/{id}/decisions` | Not repeatable: a decided request leaves the queue, so the second request answers `404 resource.not_found` |
| `POST` | creation of items, categories, locations, departments, features, users, maintenance records | Not idempotent: a duplicate name, inventory number or e-mail is rejected with `409`; maintenance records may be created twice |

The API has no idempotency keys. Because bookings block their dates and status changes follow a fixed state machine, an accidental repeat cannot create a double booking or change a state twice; the client receives an error that tells it the first request already succeeded. After a network error on a `POST`, read the resource (for example `GET /api/v1/me/bookings`) before you retry.

## Concurrent requests

| Situation | Behaviour |
|---|---|
| Two employees request the same item for overlapping dates at the same moment | The database accepts exactly one; the other gets `409 booking.overlap` with the conflicting periods |
| A booking and an out of service maintenance period for the same item at the same moment | Both lock the item row; the second sees the first and is rejected (`409 booking.item_under_maintenance` or `409 maintenance.confirmation_required`) |
| Two users change the same booking or item at the same moment | Optimistic concurrency on the row version; the second gets `409 concurrency.conflict`. Reload and repeat if the change still makes sense |
| The connection to the database drops while it resumes from idle | The API retries the whole transaction up to five times before it answers `500 server.unexpected` |
