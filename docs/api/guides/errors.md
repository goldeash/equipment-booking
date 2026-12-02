# Errors

Every error response has the media type `application/problem+json` and follows [RFC 9457 problem details](https://www.rfc-editor.org/rfc/rfc9457). Clients should decide what to do from the HTTP status and the stable `code`; `detail` is a message for people and may change between versions.

## Structure

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is already booked for some of the selected dates.",
  "instance": "/api/v1/bookings",
  "conflictingPeriods": [
    { "startDate": "2026-12-02", "endDate": "2026-12-04" }
  ],
  "code": "booking.overlap",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

| Field | Always | Meaning |
|---|---|---|
| `type` | no | Link to the definition of the HTTP status; absent for `429` |
| `title` | yes | Short summary of the kind of error, for example `Validation failed` |
| `status` | yes | HTTP status code, the same as the response status |
| `detail` | no | Explanation of this occurrence; absent when the framework rejects the request (`401` without token, `403` for a missing role) |
| `instance` | yes | Path of the request |
| `code` | yes | Stable machine readable code, see the taxonomy below |
| `traceId` | yes | Correlation id of the request; the same value is in the `X-Correlation-ID` response header and in the server logs. Quote it when you report a problem |
| `errors` | for `validation.failed` | Messages per field, the field names in camelCase. When the body is not valid JSON or a value has the wrong JSON type, the key is the JSON path of the value, for example `$.startDate` |
| `conflictingPeriods` | for `booking.overlap` | Booked periods that overlap the requested dates |
| `affectedBookings` | for `maintenance.confirmation_required` | Bookings that the maintenance would cancel |

A client may send its own `X-Correlation-ID` header (up to 64 letters, digits, hyphens and underscores); the API then uses it as `traceId`, otherwise it creates one.

Validation error example:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more fields are invalid.",
  "instance": "/api/v1/bookings",
  "errors": {
    "endDate": ["The end date must not be before the start date."]
  },
  "code": "validation.failed",
  "traceId": "1d62409fa6714719ae6df7be27e16251"
}
```

## Status codes

| Status | When | Client reaction |
|---|---|---|
| `200`, `201`, `204` | Success; `201` returns the created resource, `204` has no body | |
| `400` | The request is malformed or a field is invalid | Show the messages of `errors` next to the fields; do not retry unchanged |
| `401` | No or expired access token, wrong credentials or invalid refresh token | Refresh once ([authentication](authentication.md)); after a failed refresh sign in again |
| `403` | The role does not allow the action | Hide the action for this role; do not retry |
| `404` | The resource does not exist or is not visible to the user | Show "not found"; reload lists |
| `409` | Conflict with the current state of data: overlap, duplicate, concurrent change, confirmation needed | See the code: choose other dates, another name, reload and repeat, or confirm |
| `422` | A business rule does not allow the action now | Show `detail`; the action may become possible later (for example after the return of an item) |
| `429` | Too many requests | Wait up to a minute, then retry once ([rate limits](rate-limits.md)) |
| `500` | Unexpected server error | Retry later; report the `traceId` if it persists |
| `503` | A service the request needs is unavailable (the language model of the assistant) | Retry after a minute; use the catalogue search meanwhile |

## Error codes

| Code | Status | Meaning | Recovery |
|---|---|---|---|
| `validation.failed` | 400 | One or more fields or query parameters are invalid; see `errors` | Correct the fields |
| `auth.unauthorized` | 401 | No valid access token, or the user no longer exists | Refresh the session or sign in |
| `auth.invalid_credentials` | 401 | Wrong e-mail or password, inactive or temporarily locked account (the same answer for all, on purpose) | Check the credentials; after 5 failures wait 15 minutes |
| `auth.invalid_refresh_token` | 401 | The refresh cookie is missing, expired, revoked or reused | Sign in again |
| `access.forbidden` | 403 | The role of the user does not allow the action | None; the action is not available for this role |
| `resource.not_found` | 404 | The resource does not exist or is hidden from the user | Reload; check the identifier |
| `booking.overlap` | 409 | The item is already booked for some of the dates; `conflictingPeriods` lists them | Choose dates outside the listed periods |
| `booking.item_under_maintenance` | 409 | The item is out of service for maintenance on some of the dates | Choose other dates or another item |
| `concurrency.conflict` | 409 | Another request changed the booking or item at the same time | Reload the resource and repeat the action if it still makes sense |
| `equipment.duplicate_inventory_number` | 409 | Another item already has this inventory number | Use a unique inventory number |
| `reference.duplicate_name` | 409 | A category, location, department or feature with this name exists | Use another name |
| `user.duplicate_email` | 409 | A user with this e-mail address exists | Use another address or edit the existing user |
| `maintenance.confirmation_required` | 409 | Bookings exist in the out of service period; `affectedBookings` lists them | Repeat with `"confirmCancellation": true` to cancel them and notify the employees |
| `booking.start_date_in_past` | 422 | The start date is before today in the organisation time zone | Choose today or a later date |
| `booking.item_overdue` | 422 | The item has an overdue loan and stays blocked until it is returned | Choose another item or wait for the return |
| `booking.item_still_on_loan` | 422 | The item of an approved booking cannot be issued because the previous loan is not returned | Record the return of the previous loan first |
| `booking.invalid_transition` | 422, 409 | The booking cannot change to the requested status from its current one (for example cancel an issued booking): `422` when the API detects it, `409` when a concurrent request changed the booking first and the database rejects the change | Reload the booking; see the allowed transitions in [concepts](concepts.md) |
| `booking.start_date_not_reached` | 422 | The item can be issued from the start date of the booking | Issue it on or after the start date |
| `booking.own_request` | 422 | A manager tried to decide an own request | Another manager of the department decides it |
| `booking.decline_comment_required` | 422 | A decline needs a comment | Add a comment (reported as `validation.failed` with the field `comment`) |
| `booking.invalid_purpose` | 422 | The purpose has fewer than 3 or more than 1000 characters after surrounding spaces are removed | Correct the purpose |
| `booking.invalid_date_range` | 422 | The end date is before the start date | Correct the dates (reported as `validation.failed` with the field `endDate`) |
| `loan.damage_comment_required` | 422 | A damaged return needs a comment | Describe the damage (reported as `validation.failed` with the field `comment`) |
| `equipment.retired` | 422 | The item is retired and cannot be changed or booked | Use another item |
| `equipment.has_future_bookings` | 422 | The item cannot be retired while current or future bookings or an overdue loan exist | Cancel or complete them, or record the return first |
| `equipment.invalid_value` | 422 | The value of an item is negative | Correct the value (reported as `validation.failed` with the field `value`) |
| `category.invalid_max_loan_days` | 422 | The maximum loan duration is less than one day | Correct the value (reported as `validation.failed` with the field `maxLoanDays`) |
| `maintenance.invalid_period` | 422 | The item is on loan in the maintenance period | Record the return first or choose later dates; an end before the start is reported as `validation.failed` |
| `settings.invalid_threshold` | 422 | The low value threshold is not above zero | Correct the value (reported as `validation.failed` with the field `lowValueThreshold`) |
| `settings.invalid_retention_period` | 422 | The retention period is shorter than 30 days | Correct the value (reported as `validation.failed` with the field `retentionDays`) |
| `user.self_change_not_allowed` | 422 | An administrator tried to deactivate the own account or remove the own administrator role | Ask another administrator |
| `request.rate_limited` | 429 | The request limit of the client address was exceeded | Wait up to a minute, then retry once |
| `server.unexpected` | 500 | Unexpected error, logged with the `traceId` | Retry later; report the `traceId` |
| `assistant.unavailable` | 503 | No language model is configured, or every model failed, timed out or was rate limited | Retry after a minute or use the catalogue search |

Codes marked "reported as `validation.failed`" are domain rules that the request validation already enforces with the same limits, so a client receives `400 validation.failed` with a message for the field instead. The domain keeps them as a second line of defence; the specification lists them only in the enumeration of `code`, not as responses of an operation.

The codes are part of the API contract: an existing code keeps its meaning within a major version, new codes may be added ([versioning](versioning.md)). The list of codes is also the `enum` of the `code` property of the `ProblemDetails` model in the specification.

## Rules enforced by the database

The API checks every rule before it writes. The database checks the most important rules again, so they hold for concurrent requests too; the API translates database errors into the same codes:

| Database error | API response |
|---|---|
| Exclusion violation of `ex_bookings_no_overlap` | `409 booking.overlap` |
| SQLSTATE `EB001` (booking and maintenance overlap) | `409 booking.item_under_maintenance` |
| SQLSTATE `EB002` (status change not allowed) | `409 booking.invalid_transition` |
| SQLSTATE `EB003` (item with an overdue loan) | `422 booking.item_overdue` |
| SQLSTATE `EB004` (user may not record the action) | `403 access.forbidden` |
| Unique violation of the inventory number, e-mail or a name | `409 equipment.duplicate_inventory_number`, `409 user.duplicate_email`, `409 reference.duplicate_name` |

Two simultaneous requests for the same dates therefore never both succeed: one gets `201`, the other `409 booking.overlap`.
