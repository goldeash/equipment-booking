<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Approval assessments

Decision log of the approval route with the result and compared values of every policy check.

- [GET /api/v1/approval-assessments](#get-apiv1approval-assessments)

## GET /api/v1/approval-assessments

**Lists assessments with the result of every policy check, the purpose check and the outcome.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| outcome | query | string | no | Optional outcome filter: pending, approved or routed. |
| from | query | string (date) | no | Optional first day (UTC) of the assessment time. |
| to | query | string (date) | no | Optional last day (UTC) of the assessment time, not before from. |
| page | query | integer (int32) | no | Page number, starting at 1. |
| pageSize | query | integer (int32) | no | Number of items per page, 1 to 100. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [PagedResultOfAssessmentLogEntry](models.md#pagedresultofassessmentlogentry). |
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
      "id": 881,
      "bookingId": 1245,
      "itemName": "Canon EOS R50",
      "inventoryNumber": "EQ-CAM-003",
      "assessedAt": "2026-11-23T09:14:01+00:00",
      "checks": [
        {
          "code": "category_auto_approval",
          "name": "Automatic approval is switched on for the category",
          "passed": true,
          "observedValue": null,
          "limitValue": null
        },
        {
          "code": "max_duration",
          "name": "The loan does not exceed the maximum duration of the category",
          "passed": true,
          "observedValue": 3,
          "limitValue": 7
        },
        {
          "code": "not_specialised",
          "name": "Neither the item nor its category is specialised",
          "passed": true,
          "observedValue": null,
          "limitValue": null
        },
        {
          "code": "organisation_auto_approval",
          "name": "Automatic approval is switched on for the organisation",
          "passed": true,
          "observedValue": null,
          "limitValue": null
        },
        {
          "code": "value_threshold",
          "name": "The item value is below the low value threshold",
          "passed": false,
          "observedValue": 799,
          "limitValue": 500
        }
      ],
      "purposeResult": "not_run",
      "outcome": "routed",
      "reasons": [
        "high_value"
      ]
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
  "instance": "/api/v1/approval-assessments",
  "errors": {
    "outcome": [
      "'Outcome' must be pending, approved or routed."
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
  "instance": "/api/v1/approval-assessments",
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
  "instance": "/api/v1/approval-assessments",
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
  "instance": "/api/v1/approval-assessments",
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
  "instance": "/api/v1/approval-assessments",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
