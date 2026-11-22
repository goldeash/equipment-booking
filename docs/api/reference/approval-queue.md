<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Approval queue

Requests of the manager's department that were routed for a manual decision.

- [GET /api/v1/approval-queue](#get-apiv1approval-queue)

## GET /api/v1/approval-queue

**Lists the routed requests of the manager's department with the reasons for routing, oldest first.**

Requires the role manager.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| page | query | integer (int32) | no | Page number, starting at 1. |
| pageSize | query | integer (int32) | no | Number of items per page, 1 to 100. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [PagedResultOfApprovalQueueItem](models.md#pagedresultofapprovalqueueitem). |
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
      "itemValue": 799,
      "requesterId": 14,
      "requesterName": "Emma Clarke",
      "startDate": "2026-12-01",
      "endDate": "2026-12-03",
      "purpose": "Recording a customer interview for the case study",
      "reasons": [
        {
          "code": "high_value",
          "name": "The item is high value"
        }
      ],
      "summary": null,
      "requestedAt": "2026-11-23T09:14:00+00:00"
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
  "instance": "/api/v1/approval-queue",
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
  "instance": "/api/v1/approval-queue",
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
  "instance": "/api/v1/approval-queue",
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
  "instance": "/api/v1/approval-queue",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
