<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Settings

Organisation wide approval settings: low value threshold, automatic approval, retention and return time.

- [GET /api/v1/settings/approval](#get-apiv1settingsapproval)
- [PUT /api/v1/settings/approval](#put-apiv1settingsapproval)

## GET /api/v1/settings/approval

**Returns the low value threshold, the automatic approval switch, the retention period and the return time.**

Requires the role administrator.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [ApprovalSettingsResponse](models.md#approvalsettingsresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "lowValueThreshold": 500,
  "autoApprovalEnabled": true,
  "retentionDays": 365,
  "returnTime": "18:00:00",
  "timeZone": "Europe/Vilnius"
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/settings/approval",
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
  "instance": "/api/v1/settings/approval",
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
  "instance": "/api/v1/settings/approval",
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
  "instance": "/api/v1/settings/approval",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## PUT /api/v1/settings/approval

**Updates the settings; they apply to the next processed request.**

Requires the role administrator.

### Request body

Content type `application/json`, model [UpdateApprovalSettingsRequest](models.md#updateapprovalsettingsrequest).

Example:

```json
{
  "lowValueThreshold": 500,
  "autoApprovalEnabled": true,
  "retentionDays": 365,
  "returnTime": "18:00:00"
}
```

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [ApprovalSettingsResponse](models.md#approvalsettingsresponse). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "lowValueThreshold": 500,
  "autoApprovalEnabled": true,
  "retentionDays": 365,
  "returnTime": "18:00:00",
  "timeZone": "Europe/Vilnius"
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
  "instance": "/api/v1/settings/approval",
  "errors": {
    "retentionDays": [
      "'Retention Days' must be between 30 and 3650. You entered 10."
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
  "instance": "/api/v1/settings/approval",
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
  "instance": "/api/v1/settings/approval",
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
  "instance": "/api/v1/settings/approval",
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
  "instance": "/api/v1/settings/approval",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
