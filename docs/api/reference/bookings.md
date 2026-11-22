<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Bookings

Requests for an item for a date range: create, view, change dates, cancel, decide, issue and return.

- [POST /api/v1/bookings](#post-apiv1bookings)
- [GET /api/v1/bookings/{id}](#get-apiv1bookingsid)
- [PATCH /api/v1/bookings/{id}](#patch-apiv1bookingsid)
- [POST /api/v1/bookings/{id}/cancellation](#post-apiv1bookingsidcancellation)
- [POST /api/v1/bookings/{id}/decisions](#post-apiv1bookingsiddecisions)
- [GET /api/v1/bookings/{id}/requester-history](#get-apiv1bookingsidrequester-history)
- [POST /api/v1/bookings/{id}/loan](#post-apiv1bookingsidloan)
- [PUT /api/v1/bookings/{id}/loan/return](#put-apiv1bookingsidloanreturn)

## POST /api/v1/bookings

**Requests an item for a date range; the request blocks the item and runs the approval route.**

An overlapping request is rejected with 409 and the conflicting periods in "conflictingPeriods".

Requires a signed in user.

### Request body

Content type `application/json`, model [CreateBookingRequest](models.md#createbookingrequest).

Example:

```json
{
  "equipmentItemId": 46,
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study"
}
```

### Responses

| Status | Description |
|---|---|
| 201 | Created. Model [BookingDetails](models.md#bookingdetails). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 409 | Conflict. Error codes:<br>- `booking.overlap`: The item is already booked for some of the selected dates.<br>- `booking.item_under_maintenance`: The item is out of service for maintenance on some of the selected dates. |
| 422 | Business rule violated. Error codes:<br>- `booking.start_date_in_past`: The start date must not be in the past.<br>- `booking.item_overdue`: The item has not been returned from an overdue loan yet, so it cannot be booked.<br>- `equipment.retired`: The item is retired and can no longer be changed or booked.<br>- `booking.invalid_purpose`: The purpose must contain 3 to 1000 characters. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>201 routed request</summary>

Content type `application/json`:

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "requested",
  "cancellation": null,
  "decision": null,
  "loan": null,
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": true,
  "canChangeDates": true
}
```

</details>

<details><summary>400 validation.failed</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more fields are invalid.",
  "instance": "/api/v1/bookings",
  "errors": {
    "endDate": [
      "The end date must not be before the start date."
    ]
  },
  "code": "validation.failed",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Equipment item '46' was not found.",
  "instance": "/api/v1/bookings",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.overlap</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is already booked for some of the selected dates.",
  "instance": "/api/v1/bookings",
  "conflictingPeriods": [
    {
      "startDate": "2026-12-02",
      "endDate": "2026-12-04"
    }
  ],
  "code": "booking.overlap",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.item_under_maintenance</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is out of service for maintenance on some of the selected dates.",
  "instance": "/api/v1/bookings",
  "code": "booking.item_under_maintenance",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.start_date_in_past</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The start date must not be in the past.",
  "instance": "/api/v1/bookings",
  "code": "booking.start_date_in_past",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.item_overdue</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item has not been returned from an overdue loan yet, so it cannot be booked.",
  "instance": "/api/v1/bookings",
  "code": "booking.item_overdue",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 equipment.retired</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item is retired and can no longer be changed or booked.",
  "instance": "/api/v1/bookings",
  "code": "equipment.retired",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.invalid_purpose</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The purpose must contain 3 to 1000 characters.",
  "instance": "/api/v1/bookings",
  "code": "booking.invalid_purpose",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/bookings/{id}

**Returns a booking to its requester, the manager of the requester's department or an administrator.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the booking. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [BookingDetails](models.md#bookingdetails). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Booking '1245' was not found. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "requested",
  "cancellation": null,
  "decision": null,
  "loan": null,
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": true,
  "canChangeDates": true
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings/1245",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Booking '1245' was not found.",
  "instance": "/api/v1/bookings/1245",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings/1245",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings/1245",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## PATCH /api/v1/bookings/{id}

**Changes the dates of a requested or approved booking; the request is checked and routed again.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the booking. |

### Request body

Content type `application/json`, model [ChangeBookingDatesRequest](models.md#changebookingdatesrequest).

Example:

```json
{
  "startDate": "2026-12-02",
  "endDate": "2026-12-04"
}
```

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [BookingDetails](models.md#bookingdetails). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Booking '1245' was not found. |
| 409 | Conflict. Error codes:<br>- `booking.overlap`: The item is already booked for some of the selected dates.<br>- `booking.item_under_maintenance`: The item is out of service for maintenance on some of the selected dates.<br>- `concurrency.conflict`: The resource was changed by another request. Reload it and try again.<br>- `booking.invalid_transition`: The status change is not allowed. |
| 422 | Business rule violated. Error codes:<br>- `booking.invalid_transition`: A booking with the status 'issued' cannot change to 'requested'.<br>- `booking.start_date_in_past`: The start date must not be in the past.<br>- `booking.item_overdue`: The item has not been returned from an overdue loan yet, so it cannot be booked. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "requested",
  "cancellation": null,
  "decision": null,
  "loan": null,
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": true,
  "canChangeDates": true
}
```

<details><summary>400 validation.failed</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more fields are invalid.",
  "instance": "/api/v1/bookings/1245",
  "errors": {
    "endDate": [
      "The end date must not be before the start date."
    ]
  },
  "code": "validation.failed",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings/1245",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Booking '1245' was not found.",
  "instance": "/api/v1/bookings/1245",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.overlap</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is already booked for some of the selected dates.",
  "instance": "/api/v1/bookings/1245",
  "conflictingPeriods": [
    {
      "startDate": "2026-12-02",
      "endDate": "2026-12-04"
    }
  ],
  "code": "booking.overlap",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.item_under_maintenance</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is out of service for maintenance on some of the selected dates.",
  "instance": "/api/v1/bookings/1245",
  "code": "booking.item_under_maintenance",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 concurrency.conflict</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Concurrent update",
  "status": 409,
  "detail": "The resource was changed by another request. Reload it and try again.",
  "instance": "/api/v1/bookings/1245",
  "code": "concurrency.conflict",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The status change is not allowed.",
  "instance": "/api/v1/bookings/1245",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "A booking with the status 'issued' cannot change to 'requested'.",
  "instance": "/api/v1/bookings/1245",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.start_date_in_past</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The start date must not be in the past.",
  "instance": "/api/v1/bookings/1245",
  "code": "booking.start_date_in_past",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.item_overdue</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item has not been returned from an overdue loan yet, so it cannot be booked.",
  "instance": "/api/v1/bookings/1245",
  "code": "booking.item_overdue",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings/1245",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings/1245",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/bookings/{id}/cancellation

**Cancels a requested or approved booking and frees its dates.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the booking. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [BookingDetails](models.md#bookingdetails). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Booking '1245' was not found. |
| 409 | Conflict. Error codes:<br>- `concurrency.conflict`: The resource was changed by another request. Reload it and try again.<br>- `booking.invalid_transition`: The status change is not allowed. |
| 422 | Business rule violated. Error codes:<br>- `booking.invalid_transition`: A booking with the status 'issued' cannot change to 'cancelled'. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>200 cancelled</summary>

Content type `application/json`:

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "cancelled",
  "cancellation": {
    "code": "by_requester",
    "name": "Cancelled by the requester"
  },
  "decision": null,
  "loan": null,
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": false,
  "canChangeDates": false
}
```

</details>

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings/1245/cancellation",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Booking '1245' was not found.",
  "instance": "/api/v1/bookings/1245/cancellation",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 concurrency.conflict</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Concurrent update",
  "status": 409,
  "detail": "The resource was changed by another request. Reload it and try again.",
  "instance": "/api/v1/bookings/1245/cancellation",
  "code": "concurrency.conflict",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The status change is not allowed.",
  "instance": "/api/v1/bookings/1245/cancellation",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "A booking with the status 'issued' cannot change to 'cancelled'.",
  "instance": "/api/v1/bookings/1245/cancellation",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings/1245/cancellation",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings/1245/cancellation",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/bookings/{id}/decisions

**Approves or declines a routed request of the manager's department; a decline needs a comment.**

Requires the role manager.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the booking. |

### Request body

Content type `application/json`, model [DecideRequest](models.md#deciderequest).

Example:

```json
{
  "outcome": "approved",
  "comment": "Approved for the customer interview."
}
```

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [BookingDetails](models.md#bookingdetails). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Routed request '1245' was not found. |
| 409 | Conflict. Error codes:<br>- `concurrency.conflict`: The resource was changed by another request. Reload it and try again.<br>- `booking.invalid_transition`: The status change is not allowed. |
| 422 | Business rule violated. Error codes:<br>- `booking.own_request`: A manager cannot decide on an own request.<br>- `booking.invalid_transition`: A booking with the status 'approved' cannot change to 'approved'. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>200 approved</summary>

Content type `application/json`:

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "approved",
  "cancellation": null,
  "decision": {
    "source": "manager",
    "outcome": "approved",
    "decidedByName": "Daniel Hughes",
    "comment": null,
    "decidedAt": "2026-11-23T12:14:00+00:00"
  },
  "loan": null,
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": false,
  "canChangeDates": false
}
```

</details>

<details><summary>400 validation.failed</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more fields are invalid.",
  "instance": "/api/v1/bookings/1245/decisions",
  "errors": {
    "comment": [
      "A comment is required to decline a request."
    ]
  },
  "code": "validation.failed",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>403 access.forbidden</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Routed request '1245' was not found.",
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 concurrency.conflict</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Concurrent update",
  "status": 409,
  "detail": "The resource was changed by another request. Reload it and try again.",
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "concurrency.conflict",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The status change is not allowed.",
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.own_request</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "A manager cannot decide on an own request.",
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "booking.own_request",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "A booking with the status 'approved' cannot change to 'approved'.",
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings/1245/decisions",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/bookings/{id}/requester-history

**Returns the return history of the requester to the department manager.**

Requires the role manager.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the booking. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [RequesterHistoryResponse](models.md#requesterhistoryresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Booking '1245' was not found. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "loanCount": 12,
  "lateReturnCount": 1,
  "lastLateReturnAt": "2026-09-18T10:05:00+00:00"
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings/1245/requester-history",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>403 access.forbidden</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "instance": "/api/v1/bookings/1245/requester-history",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Booking '1245' was not found.",
  "instance": "/api/v1/bookings/1245/requester-history",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings/1245/requester-history",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings/1245/requester-history",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/bookings/{id}/loan

**Records the issue of an approved booking from its start date.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the booking. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [BookingDetails](models.md#bookingdetails). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Booking '1245' was not found. |
| 409 | Conflict. Error codes:<br>- `concurrency.conflict`: The resource was changed by another request. Reload it and try again.<br>- `booking.invalid_transition`: The status change is not allowed. |
| 422 | Business rule violated. Error codes:<br>- `booking.start_date_not_reached`: The item can be issued from the start date of the booking.<br>- `booking.item_still_on_loan`: The item has not been returned from the previous loan yet.<br>- `booking.invalid_transition`: A booking with the status 'requested' cannot change to 'issued'. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>200 issued</summary>

Content type `application/json`:

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "issued",
  "cancellation": null,
  "decision": {
    "source": "manager",
    "outcome": "approved",
    "decidedByName": "Daniel Hughes",
    "comment": null,
    "decidedAt": "2026-11-23T12:14:00+00:00"
  },
  "loan": {
    "issuedAt": "2026-12-01T08:30:00+00:00",
    "dueAt": "2026-12-03T16:00:00+00:00",
    "returnedAt": null,
    "returnConditionCode": null,
    "returnComment": null
  },
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": false,
  "canChangeDates": false
}
```

</details>

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings/1245/loan",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>403 access.forbidden</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "instance": "/api/v1/bookings/1245/loan",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Booking '1245' was not found.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 concurrency.conflict</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Concurrent update",
  "status": 409,
  "detail": "The resource was changed by another request. Reload it and try again.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "concurrency.conflict",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The status change is not allowed.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.start_date_not_reached</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item can be issued from the start date of the booking.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "booking.start_date_not_reached",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.item_still_on_loan</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item has not been returned from the previous loan yet.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "booking.item_still_on_loan",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "A booking with the status 'requested' cannot change to 'issued'.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings/1245/loan",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## PUT /api/v1/bookings/{id}/loan/return

**Records the return of an issued or overdue loan with the condition of the item.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the booking. |

### Request body

Content type `application/json`, model [ReturnLoanRequest](models.md#returnloanrequest).

Example:

```json
{
  "conditionCode": "damaged",
  "comment": "The lens cap is missing."
}
```

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [BookingDetails](models.md#bookingdetails). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Booking '1245' was not found. |
| 409 | Conflict. Error codes:<br>- `concurrency.conflict`: The resource was changed by another request. Reload it and try again.<br>- `booking.invalid_transition`: The status change is not allowed. |
| 422 | Business rule violated. Error codes:<br>- `booking.invalid_transition`: A booking with the status 'approved' cannot change to 'returned'. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>200 returned</summary>

Content type `application/json`:

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "returned",
  "cancellation": null,
  "decision": {
    "source": "manager",
    "outcome": "approved",
    "decidedByName": "Daniel Hughes",
    "comment": null,
    "decidedAt": "2026-11-23T12:14:00+00:00"
  },
  "loan": {
    "issuedAt": "2026-12-01T08:30:00+00:00",
    "dueAt": "2026-12-03T16:00:00+00:00",
    "returnedAt": "2026-12-03T14:00:00+00:00",
    "returnConditionCode": "damaged",
    "returnComment": "The lens cap is missing."
  },
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": false,
  "canChangeDates": false
}
```

</details>

<details><summary>400 validation.failed</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more fields are invalid.",
  "instance": "/api/v1/bookings/1245/loan/return",
  "errors": {
    "comment": [
      "A comment describing the damage is required."
    ]
  },
  "code": "validation.failed",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "auth.unauthorized",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>403 access.forbidden</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Booking '1245' was not found.",
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 concurrency.conflict</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Concurrent update",
  "status": 409,
  "detail": "The resource was changed by another request. Reload it and try again.",
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "concurrency.conflict",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The status change is not allowed.",
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 booking.invalid_transition</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "A booking with the status 'approved' cannot change to 'returned'.",
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "booking.invalid_transition",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "request.rate_limited",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>500 server.unexpected</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Unexpected error",
  "status": 500,
  "detail": "An unexpected error occurred.",
  "instance": "/api/v1/bookings/1245/loan/return",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
