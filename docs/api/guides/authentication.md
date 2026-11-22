# Authentication and authorisation

The API uses short lived JWT access tokens in the `Authorization` header and a long lived refresh token in an HttpOnly cookie. Every endpoint requires a signed in user unless the reference says "No access token required".

## Sessions

```mermaid
sequenceDiagram
    autonumber
    participant C as Client (browser)
    participant A as API
    participant D as Database
    C->>A: POST /api/v1/auth/sessions {email, password}
    A->>D: find user, verify PBKDF2 hash, store hash of new refresh token
    A-->>C: 200 {accessToken, accessTokenExpiresAt, user} + Set-Cookie eb_refresh
    C->>A: GET /api/v1/me (Authorization: Bearer accessToken)
    A-->>C: 200 profile
    Note over C,A: 15 minutes later the access token expires
    C->>A: GET /api/v1/me (expired token)
    A-->>C: 401 auth.unauthorized
    C->>A: POST /api/v1/auth/sessions/refresh (cookie eb_refresh)
    A->>D: revoke old refresh token, store new one
    A-->>C: 200 new accessToken + new eb_refresh cookie
    C->>A: retry GET /api/v1/me
    A-->>C: 200 profile
    C->>A: DELETE /api/v1/auth/sessions/current (cookie)
    A->>D: revoke refresh token
    A-->>C: 204, cookie deleted
```

| Step | Endpoint | Notes |
|---|---|---|
| Sign in | `POST /api/v1/auth/sessions` | Body `{"email", "password"}`. Returns the access token and the user profile, sets the refresh cookie |
| Use the token | any endpoint | Header `Authorization: Bearer <accessToken>` |
| Renew | `POST /api/v1/auth/sessions/refresh` | No body; the browser sends the cookie. Returns a new access token and rotates the cookie |
| Sign out | `DELETE /api/v1/auth/sessions/current` | Revokes the refresh token and deletes the cookie; always `204` |
| Profile | `GET /api/v1/me` | The signed in user with role and department |

## Tokens

| Token | Lifetime | Where it lives | Content |
|---|---|---|---|
| Access token (JWT, HMAC SHA-256) | 15 minutes, `accessTokenExpiresAt` in the response; 30 seconds of clock skew are tolerated | In the memory of the client only; never in local storage, cookies or URLs | Subject (user id), `role`, `department_id`, issuer `equipment-booking-api`, audience `equipment-booking-web` |
| Refresh token | 7 days | Cookie `eb_refresh`: `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/v1/auth`; the database stores only its SHA-256 hash | Random value without meaning |

Refresh tokens rotate: every refresh revokes the presented token and issues a new one. If a revoked token is presented again, including a token revoked by sign out, the API treats it as stolen and revokes every session of that user; the next refresh of any device answers `401 auth.invalid_refresh_token`.

The API also ends all sessions of a user when an administrator changes the role or department of the user, deactivates the user or sets a new password. Access tokens that were already issued stay valid until they expire, at most 15 minutes.

## Sign in rules

- E-mail addresses are compared without regard to case.
- After 5 failed attempts the account is locked for 15 minutes.
- Wrong password, unknown e-mail, inactive account and locked account all return the same `401 auth.invalid_credentials` with the same message, so the response does not reveal whether an account exists.
- Sign in and refresh share a limit of 10 requests per minute per client IP address ([rate limits](rate-limits.md)).
- Passwords set by administrators have 12 to 128 characters with letters and digits; they are stored only as salted PBKDF2-HMAC-SHA512 hashes.

## Roles

Each user has exactly one role. The role is a claim of the access token and is checked on every request.

| Role | Can |
|---|---|
| `employee` | Search the catalogue, see booked periods, request items, see, change and cancel own bookings, read own notifications |
| `manager` | Everything an employee can, plus: see and decide the routed requests of the own department (never an own request), see the return history of a requester of the own department |
| `administrator` | Everything an employee can, plus: issue and receive items, manage equipment, maintenance, categories, locations, departments, features, users and the approval settings, read the decision log and item history |

A request with a valid token but without the required role gets `403 access.forbidden`. Data of other employees is hidden as if it did not exist: `GET /api/v1/bookings/{id}` of someone else's booking returns `404 resource.not_found`, except for the manager of the requester's department and administrators.

## Security notes for client developers

- Keep the access token in memory. Do not write it to local storage, session storage or logs, and never put it into a URL.
- Call the API from the same site as the web application, or configure the allowed origins (`Cors__AllowedOrigins__0`) on the server; the refresh cookie is `SameSite=Strict` and only sent to `/api/v1/auth`.
- On `401` call the refresh endpoint once, then repeat the original request. If the refresh fails, send the user to the sign in page; do not retry in a loop.
- Use HTTPS outside local development. The refresh cookie has the `Secure` attribute.
- Do not put personal data into the purpose of a booking; the purpose may be sent to the AI assistant.
