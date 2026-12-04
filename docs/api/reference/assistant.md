<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Assistant

AI assistant that finds equipment from a request in ordinary language with read only catalogue tools; usage metrics for administrators.

- [POST /api/v1/assistant/replies](#post-apiv1assistantreplies)
- [GET /api/v1/assistant/metrics](#get-apiv1assistantmetrics)

## POST /api/v1/assistant/replies

**Sends the conversation and returns the reply of the assistant with the catalogue items it looked up.**

Requires a signed in user.

### Request body

Content type `application/json`, model [AssistantRequest](models.md#assistantrequest).

Example:

```json
{
  "messages": [
    {
      "role": "user",
      "content": "I need a camera for a customer interview from 1 to 3 December"
    }
  ]
}
```

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [AssistantReply](models.md#assistantreply). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |
| 503 | Service unavailable. Error codes:<br>- `assistant.unavailable`: The assistant is temporarily unavailable. Please try again in a minute or use the catalogue search. |

Example response 200 (`application/json`):

```json
{
  "reply": "These cameras are free from 1 to 3 December:\n\n- **Canon EOS R50** (EQ-CAM-003): 4K video and a wireless microphone input, good for interviews.\n\nOpen the item to send a request; cameras can be borrowed for up to 7 days.",
  "outcome": "answered",
  "items": [
    {
      "id": 46,
      "inventoryNumber": "EQ-CAM-003",
      "name": "Canon EOS R50",
      "categoryName": "Cameras"
    }
  ],
  "toolsUsed": [
    "search_catalogue",
    "get_item_details"
  ],
  "model": "openai/gpt-oss-120b",
  "usedFallback": false,
  "availableFrom": "2026-12-01",
  "availableTo": "2026-12-03"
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
  "instance": "/api/v1/assistant/replies",
  "errors": {
    "messages[0].content": [
      "The message must not be empty."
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
  "instance": "/api/v1/assistant/replies",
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
  "instance": "/api/v1/assistant/replies",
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
  "instance": "/api/v1/assistant/replies",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>503 assistant.unavailable</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.4",
  "title": "Service unavailable",
  "status": 503,
  "detail": "The assistant is temporarily unavailable. Please try again in a minute or use the catalogue search.",
  "instance": "/api/v1/assistant/replies",
  "code": "assistant.unavailable",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/assistant/metrics

**Returns usage metrics of the assistant since the start of the API instance.**

Requires the role administrator.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [AssistantMetricsResponse](models.md#assistantmetricsresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "since": "2026-11-23T09:14:00+00:00",
  "messages": 42,
  "answered": 38,
  "refused": 3,
  "failed": 1,
  "fallbackAnswers": 2,
  "correctedAnswers": 4,
  "unresolvedAnswers": 0,
  "averageResponseMilliseconds": 1840,
  "maxResponseMilliseconds": 6210,
  "inputTokens": 61200,
  "outputTokens": 9300,
  "toolCalls": {
    "search_catalogue": 35,
    "get_item_details": 14,
    "get_booked_periods": 9,
    "list_categories": 4,
    "list_locations_and_features": 1
  },
  "purposeChecks": {
    "match": 12,
    "no_match": 5,
    "unavailable": 1
  }
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/assistant/metrics",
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
  "instance": "/api/v1/assistant/metrics",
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
  "instance": "/api/v1/assistant/metrics",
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
  "instance": "/api/v1/assistant/metrics",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
