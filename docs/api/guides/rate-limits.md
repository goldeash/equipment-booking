# Rate limits

The API limits requests per client IP address with fixed windows of one minute. A window starts with the first request of the address, not at a full minute of the clock. The limits protect the service and slow down password guessing.

| Limit | Applies to | Requests per minute |
|---|---|---|
| Authentication | `POST /api/v1/auth/sessions` and `POST /api/v1/auth/sessions/refresh` together (one shared budget), per IP address | 10 |
| Assistant | `POST /api/v1/assistant/replies`, per signed in user | 10 |
| Global | every request, per IP address | 300 |

The values are configuration (`RateLimiting__AuthenticationPermitsPerMinute`, `RateLimiting__AssistantPermitsPerMinute`, `RateLimiting__GlobalPermitsPerMinute`); the table shows the defaults.

When a limit is exceeded, the API answers:

```
HTTP/1.1 429 Too Many Requests
Content-Type: application/problem+json
```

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

The response has no `Retry-After` header. The window ends at most one minute after its first request, so clients should not retry immediately: wait up to a minute, then retry once. A browser client of a single user stays far below the limits; the global limit matters for scripts and integrations, which should cache reference data (categories, locations, features) instead of loading it before every request.

Account lockout is a separate protection: after 5 wrong passwords an account is locked for 15 minutes regardless of the client address ([authentication](authentication.md)).
