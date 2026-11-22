<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Current user

Profile, own bookings and in-app notifications of the signed in user.

- [GET /api/v1/me](#get-apiv1me)
- [PUT /api/v1/me/privacy-notice-acknowledgement](#put-apiv1meprivacy-notice-acknowledgement)
- [GET /api/v1/me/bookings](#get-apiv1mebookings)
- [GET /api/v1/me/notifications](#get-apiv1menotifications)
- [GET /api/v1/me/notifications/unread-count](#get-apiv1menotificationsunread-count)
- [PUT /api/v1/me/notifications/{id}/read-state](#put-apiv1menotificationsidread-state)
- [PUT /api/v1/me/notifications/read-state](#put-apiv1menotificationsread-state)

## GET /api/v1/me

**Returns the profile of the signed in user.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [CurrentUserResponse](models.md#currentuserresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "id": 14,
  "email": "employee@company.example",
  "fullName": "Emma Clarke",
  "role": "employee",
  "departmentId": 1,
  "departmentName": "Engineering",
  "privacyNoticeAcknowledged": true
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/me",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/me",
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
  "instance": "/api/v1/me",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## PUT /api/v1/me/privacy-notice-acknowledgement

**Records that the user has seen the privacy notice (acknowledgement, not consent).**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [CurrentUserResponse](models.md#currentuserresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "id": 14,
  "email": "employee@company.example",
  "fullName": "Emma Clarke",
  "role": "employee",
  "departmentId": 1,
  "departmentName": "Engineering",
  "privacyNoticeAcknowledged": true
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/me/privacy-notice-acknowledgement",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/me/privacy-notice-acknowledgement",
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
  "instance": "/api/v1/me/privacy-notice-acknowledgement",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/me/bookings

**Lists the bookings of the signed in employee with status and who decided.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| status | query | string | no | Optional status filter, for example "approved". |
| page | query | integer (int32) | no | Page number, starting at 1. |
| pageSize | query | integer (int32) | no | Number of items per page, 1 to 100. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [PagedResultOfBookingSummary](models.md#pagedresultofbookingsummary). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "items": [
    {
      "id": 1245,
      "item": {
        "id": 46,
        "inventoryNumber": "EQ-CAM-003",
        "name": "Canon EOS R50",
        "categoryName": "Cameras"
      },
      "startDate": "2026-12-01",
      "endDate": "2026-12-03",
      "status": "approved",
      "decision": {
        "source": "manager",
        "outcome": "approved",
        "decidedByName": "Daniel Hughes",
        "comment": null,
        "decidedAt": "2026-11-23T12:14:00+00:00"
      },
      "createdAt": "2026-11-23T09:14:00+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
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
  "instance": "/api/v1/me/bookings",
  "errors": {
    "status": [
      "'Status' must be one of: requested, approved, declined, cancelled, issued, returned, overdue."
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
  "instance": "/api/v1/me/bookings",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/me/bookings",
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
  "instance": "/api/v1/me/bookings",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/me/notifications

**Lists the notifications of the signed in user, newest first.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| unreadOnly | query | boolean | no | Only notifications that are not marked as read. |
| page | query | integer (int32) | no | Page number, starting at 1. |
| pageSize | query | integer (int32) | no | Number of items per page, 1 to 100. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [PagedResultOfNotificationResponse](models.md#pagedresultofnotificationresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "items": [
    {
      "id": 5120,
      "type": "request_approved",
      "title": "Request approved",
      "body": "Your request for Canon EOS R50 (2026-12-01 to 2026-12-03) was approved by Daniel Hughes.",
      "bookingId": 1245,
      "createdAt": "2026-11-23T12:14:00+00:00",
      "readAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/me/notifications",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/me/notifications",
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
  "instance": "/api/v1/me/notifications",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/me/notifications/unread-count

**Returns the number of unread notifications.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [UnreadCountResponse](models.md#unreadcountresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "count": 2
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/me/notifications/unread-count",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/me/notifications/unread-count",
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
  "instance": "/api/v1/me/notifications/unread-count",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## PUT /api/v1/me/notifications/{id}/read-state

**Marks a notification as read.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the notification. |

### Responses

| Status | Description |
|---|---|
| 204 | No content. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Notification '5120' was not found. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/me/notifications/5120/read-state",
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
  "detail": "Notification '5120' was not found.",
  "instance": "/api/v1/me/notifications/5120/read-state",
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
  "instance": "/api/v1/me/notifications/5120/read-state",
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
  "instance": "/api/v1/me/notifications/5120/read-state",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## PUT /api/v1/me/notifications/read-state

**Marks all notifications as read.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 204 | No content. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/me/notifications/read-state",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/me/notifications/read-state",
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
  "instance": "/api/v1/me/notifications/read-state",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
