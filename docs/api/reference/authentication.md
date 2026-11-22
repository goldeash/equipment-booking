<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Authentication

Sign in with e-mail and password, refresh the session with the refresh token cookie and sign out.

- [POST /api/v1/auth/sessions](#post-apiv1authsessions)
- [POST /api/v1/auth/sessions/refresh](#post-apiv1authsessionsrefresh)
- [DELETE /api/v1/auth/sessions/current](#delete-apiv1authsessionscurrent)

## POST /api/v1/auth/sessions

**Signs in with e-mail and password.**

Returns an access token for the Authorization header and sets the refresh token as an HttpOnly cookie.

No access token required.

### Request body

Content type `application/json`, model [SignInRequest](models.md#signinrequest).

Example:

```json
{
  "email": "employee@company.example",
  "password": "Your-password-123"
}
```

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [SessionResponse](models.md#sessionresponse). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.invalid_credentials`: The e-mail address or password is incorrect. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxNCJ9.signature",
  "accessTokenExpiresAt": "2026-11-23T09:29:00+00:00",
  "user": {
    "id": 14,
    "email": "employee@company.example",
    "fullName": "Emma Clarke",
    "role": "employee",
    "departmentId": 1,
    "departmentName": "Engineering",
    "privacyNoticeAcknowledged": true
  }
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
  "instance": "/api/v1/auth/sessions",
  "errors": {
    "email": [
      "'Email' is not a valid email address."
    ]
  },
  "code": "validation.failed",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>401 auth.invalid_credentials</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Authentication failed",
  "status": 401,
  "detail": "The e-mail address or password is incorrect.",
  "instance": "/api/v1/auth/sessions",
  "code": "auth.invalid_credentials",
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
  "instance": "/api/v1/auth/sessions",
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
  "instance": "/api/v1/auth/sessions",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/auth/sessions/refresh

**Issues a new access token using the refresh token cookie and rotates the cookie.**

No access token required.

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [SessionResponse](models.md#sessionresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.invalid_refresh_token`: The session has expired. Please sign in again. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxNCJ9.signature",
  "accessTokenExpiresAt": "2026-11-23T09:29:00+00:00",
  "user": {
    "id": 14,
    "email": "employee@company.example",
    "fullName": "Emma Clarke",
    "role": "employee",
    "departmentId": 1,
    "departmentName": "Engineering",
    "privacyNoticeAcknowledged": true
  }
}
```

<details><summary>401 auth.invalid_refresh_token</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Authentication failed",
  "status": 401,
  "detail": "The session has expired. Please sign in again.",
  "instance": "/api/v1/auth/sessions/refresh",
  "code": "auth.invalid_refresh_token",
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
  "instance": "/api/v1/auth/sessions/refresh",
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
  "instance": "/api/v1/auth/sessions/refresh",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## DELETE /api/v1/auth/sessions/current

**Signs out: revokes the refresh token sent in the eb_refresh cookie, if any, and deletes the cookie.**

No access token required.

### Responses

| Status | Description |
|---|---|
| 204 | No content. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>429 request.rate_limited</summary>

Content type `application/problem+json`:

```json
{
  "title": "Too many requests",
  "status": 429,
  "detail": "The request limit was exceeded. Wait a minute and try again.",
  "instance": "/api/v1/auth/sessions/current",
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
  "instance": "/api/v1/auth/sessions/current",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
