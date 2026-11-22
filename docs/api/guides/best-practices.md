# Best practices for clients

## Sessions and security

- **Keep the access token in memory** and send it in the `Authorization` header only. Do not store it in local storage, cookies or URLs, and do not log it.
- **Renew once, then sign in.** On `401` call `POST /api/v1/auth/sessions/refresh` once and repeat the request. If several requests fail at the same time, let them wait for one shared refresh call instead of refreshing in parallel: parallel refreshes present the same cookie twice, and a reused refresh token ends every session of the user. If the refresh fails, show the sign in page.
- **Renew before expiry** when convenient: `accessTokenExpiresAt` tells when the token stops working, so a client may refresh a minute earlier.
- **Keep personal data out of free text.** The purpose of a booking is visible to managers and may be sent to the AI assistant.

## Errors and retries

- **Decide by `status` and `code`,** not by `detail`. Show `detail` to people, and show the messages of `errors` next to the form fields for `validation.failed`.
- **Retry only what can succeed later:** `500` and network errors of `GET` requests with an increasing delay (for example 1, 2 and 4 seconds), giving up after three attempts; `429` once after waiting up to a minute ([rate limits](rate-limits.md)). Repeat a `PUT` only when it is repeatable ([idempotency](idempotency-and-concurrency.md)). Never retry other `4xx` errors unchanged.
- **Check before you repeat a `POST`** after a network error; the first request may have succeeded ([idempotency](idempotency-and-concurrency.md)).
- **Set timeouts.** Most requests answer within a second; a client timeout of 10 to 30 seconds covers the first request after the database resumes from idle.
- **Quote the `traceId`** of an error response (also in the `X-Correlation-ID` header) when you report a problem; you may send your own `X-Correlation-ID` to follow a request through the logs.

## Compatibility

- **Ignore unknown properties** of responses.
- **Handle unknown values** of enumerations such as statuses, notification types and error codes, for example by showing the raw value or `detail`. New values are added without a new major version ([versioning](versioning.md)).
- **Send numbers as JSON numbers** and dates as `YYYY-MM-DD`; numbers in strings are rejected.

## Bookings

- **Show the free dates before a request.** Load `GET /api/v1/equipment/{id}/booked-periods` for the visible month; an `overdue` period without end date means the item is blocked until it is returned. Still handle `409 booking.overlap`, because another employee may book the same dates a moment earlier, and use `conflictingPeriods` to explain which dates are taken.
- **Use calendar days.** Booking ranges are inclusive days in the time zone of the organisation (`timeZone` of the settings); a booking for one day has the same start and end date.
- **Follow the status, not the decision alone.** After a request, read `status` and `routing.reasons`; a routed request waits for a manager, and the notifications tell the employee about every decision.

## Lists and caching

- **Page through lists** with `page` and `pageSize` up to 100, and stop at `totalPages`.
- **Cache reference data** such as categories, locations, features, item conditions and maintenance types; they change rarely. Do not cache bookings, loans or the approval queue for long, they change with every decision.
- **Filter on the server** with the query parameters instead of loading everything and filtering in the client.
