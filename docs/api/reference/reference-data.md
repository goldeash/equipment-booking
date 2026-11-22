<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Reference data

Locations, departments, features, item conditions and maintenance types.

- [GET /api/v1/locations](#get-apiv1locations)
- [POST /api/v1/locations](#post-apiv1locations)
- [GET /api/v1/departments](#get-apiv1departments)
- [POST /api/v1/departments](#post-apiv1departments)
- [GET /api/v1/features](#get-apiv1features)
- [POST /api/v1/features](#post-apiv1features)
- [GET /api/v1/item-conditions](#get-apiv1item-conditions)
- [GET /api/v1/maintenance-types](#get-apiv1maintenance-types)

## GET /api/v1/locations

**Lists the locations.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [NamedItem](models.md#nameditem). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "id": 1,
    "name": "Main storage room"
  }
]
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/locations",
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
  "instance": "/api/v1/locations",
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
  "instance": "/api/v1/locations",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/locations

**Creates a location.**

Requires the role administrator.

### Request body

Content type `application/json`, model [CreateNamedItemRequest](models.md#createnameditemrequest).

Example:

```json
{
  "name": "Floor 4 equipment cabinet"
}
```

### Responses

| Status | Description |
|---|---|
| 201 | Created. Model [NamedItem](models.md#nameditem). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 409 | Conflict. Error codes:<br>- `reference.duplicate_name`: A record with the same unique value already exists. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 201 (`application/json`):

```json
{
  "id": 1,
  "name": "Main storage room"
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
  "instance": "/api/v1/locations",
  "errors": {
    "name": [
      "'Name' must not be empty."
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
  "instance": "/api/v1/locations",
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
  "instance": "/api/v1/locations",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 reference.duplicate_name</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "A record with the same unique value already exists.",
  "instance": "/api/v1/locations",
  "code": "reference.duplicate_name",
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
  "instance": "/api/v1/locations",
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
  "instance": "/api/v1/locations",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/departments

**Lists the departments.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [NamedItem](models.md#nameditem). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "id": 1,
    "name": "Main storage room"
  }
]
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/departments",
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
  "instance": "/api/v1/departments",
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
  "instance": "/api/v1/departments",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/departments

**Creates a department.**

Requires the role administrator.

### Request body

Content type `application/json`, model [CreateNamedItemRequest](models.md#createnameditemrequest).

Example:

```json
{
  "name": "Floor 4 equipment cabinet"
}
```

### Responses

| Status | Description |
|---|---|
| 201 | Created. Model [NamedItem](models.md#nameditem). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 409 | Conflict. Error codes:<br>- `reference.duplicate_name`: A record with the same unique value already exists. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 201 (`application/json`):

```json
{
  "id": 1,
  "name": "Main storage room"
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
  "instance": "/api/v1/departments",
  "errors": {
    "name": [
      "'Name' must not be empty."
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
  "instance": "/api/v1/departments",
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
  "instance": "/api/v1/departments",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 reference.duplicate_name</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "A record with the same unique value already exists.",
  "instance": "/api/v1/departments",
  "code": "reference.duplicate_name",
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
  "instance": "/api/v1/departments",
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
  "instance": "/api/v1/departments",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/features

**Lists the searchable item features.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [NamedItem](models.md#nameditem). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "id": 1,
    "name": "Main storage room"
  }
]
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/features",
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
  "instance": "/api/v1/features",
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
  "instance": "/api/v1/features",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/features

**Creates a feature.**

Requires the role administrator.

### Request body

Content type `application/json`, model [CreateNamedItemRequest](models.md#createnameditemrequest).

Example:

```json
{
  "name": "Floor 4 equipment cabinet"
}
```

### Responses

| Status | Description |
|---|---|
| 201 | Created. Model [NamedItem](models.md#nameditem). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 409 | Conflict. Error codes:<br>- `reference.duplicate_name`: A record with the same unique value already exists. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 201 (`application/json`):

```json
{
  "id": 1,
  "name": "Main storage room"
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
  "instance": "/api/v1/features",
  "errors": {
    "name": [
      "'Name' must not be empty."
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
  "instance": "/api/v1/features",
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
  "instance": "/api/v1/features",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 reference.duplicate_name</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "A record with the same unique value already exists.",
  "instance": "/api/v1/features",
  "code": "reference.duplicate_name",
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
  "instance": "/api/v1/features",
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
  "instance": "/api/v1/features",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/item-conditions

**Lists the item conditions from best to worst.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [CodeNameItem](models.md#codenameitem). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "code": "good",
    "name": "Good"
  }
]
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/item-conditions",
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
  "instance": "/api/v1/item-conditions",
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
  "instance": "/api/v1/item-conditions",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/maintenance-types

**Lists the maintenance types.**

Requires a signed in user.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [CodeNameItem](models.md#codenameitem). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "code": "good",
    "name": "Good"
  }
]
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/maintenance-types",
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
  "instance": "/api/v1/maintenance-types",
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
  "instance": "/api/v1/maintenance-types",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
