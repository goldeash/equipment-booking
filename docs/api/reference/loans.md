<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Loans

Loans for administrators: ready to issue, issued and overdue.

- [GET /api/v1/loans](#get-apiv1loans)

## GET /api/v1/loans

**Lists loans by state: "ready" (approved, start date reached), "active" or "overdue".**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| state | query | string | no | ready (approved, start date reached), active (issued) or overdue; active when omitted. |
| page | query | integer (int32) | no | Page number, starting at 1. |
| pageSize | query | integer (int32) | no | Number of items per page, 1 to 100. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [PagedResultOfLoanListItem](models.md#pagedresultofloanlistitem). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "items": [
    {
      "bookingId": 1245,
      "item": {
        "id": 46,
        "inventoryNumber": "EQ-CAM-003",
        "name": "Canon EOS R50",
        "categoryName": "Cameras"
      },
      "requesterName": "Emma Clarke",
      "startDate": "2026-12-01",
      "endDate": "2026-12-03",
      "status": "issued",
      "issuedAt": "2026-12-01T08:30:00+00:00",
      "dueAt": "2026-12-03T16:00:00+00:00"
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
  "instance": "/api/v1/loans",
  "errors": {
    "state": [
      "'State' must be one of: ready, active, overdue."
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
  "instance": "/api/v1/loans",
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
  "instance": "/api/v1/loans",
  "code": "access.forbidden",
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
  "instance": "/api/v1/loans",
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
  "instance": "/api/v1/loans",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
