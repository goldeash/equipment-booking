# Getting started

This guide takes you from nothing to an authenticated call in about five minutes. The examples use `curl` in a Bash shell (Git Bash on Windows works) and need no other tools; the same requests are in [examples/booking-workflow.http](../examples/booking-workflow.http) for the HTTP client of Visual Studio and VS Code. Responses are shown formatted; the API returns compact JSON.

## 1. Run the API

Follow [Run locally](../../../README.md#run-locally) in the repository README: create the database, load the demo data and start the API. It listens on http://localhost:5186.

Check that it is up:

```bash
curl http://localhost:5186/health/live
```

```
Healthy
```

## 2. Know the basics

| Item | Value |
|---|---|
| Base URL | `http://localhost:5186/api/v1` in development |
| Format | JSON (`Content-Type: application/json`); errors are `application/problem+json` |
| Authentication | Bearer access token from `POST /auth/sessions`, valid 15 minutes; a refresh token cookie renews it |
| Dates | `YYYY-MM-DD`; booking ranges are inclusive; time stamps are UTC with offset |
| Demo accounts | `employee@company.example`, `manager@company.example` (Engineering), `admin@company.example`; the password is the one given to the seeder in `EB_DEMO_PASSWORD` |

## 3. Sign in

```bash
BASE=http://localhost:5186/api/v1
read -s -p "Password: " PASSWORD; echo
curl -s -c cookies.txt -X POST "$BASE/auth/sessions" \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"employee@company.example\",\"password\":\"$PASSWORD\"}" > session.json
TOKEN=$(sed -E 's/.*"accessToken":"([^"]+)".*/\1/' session.json)
cat session.json
```

Response `200 OK`:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "accessTokenExpiresAt": "2026-11-23T09:29:00+00:00",
  "user": {
    "id": 11,
    "email": "employee@company.example",
    "fullName": "Emma Clarke",
    "role": "employee",
    "departmentId": 1,
    "departmentName": "Engineering",
    "privacyNoticeAcknowledged": true
  }
}
```

The response also sets the `eb_refresh` cookie (saved in `cookies.txt`), which renews the session; see [authentication](authentication.md).

## 4. Call a protected endpoint

```bash
curl -s "$BASE/me" -H "Authorization: Bearer $TOKEN"
```

Without the header the API answers `401` with a problem details body:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/me",
  "traceId": "946cefe1f13a4aca9166cae9b96410be",
  "code": "auth.unauthorized"
}
```

## 5. Search the catalogue

Items free for a date range, filtered by keyword:

```bash
curl -s -G "$BASE/equipment" -H "Authorization: Bearer $TOKEN" \
  --data-urlencode "q=camera" \
  --data-urlencode "availableFrom=2026-12-01" \
  --data-urlencode "availableTo=2026-12-03" \
  --data-urlencode "pageSize=5"
```

The response is one page of items with `items`, `page`, `pageSize`, `totalCount` and `totalPages`; see [pagination, filtering and sorting](pagination-filtering-sorting.md).

## Next steps

- Make and follow a booking: [tutorial](../tutorials/book-equipment.md).
- Explore every endpoint with request forms at http://localhost:5186/docs.
- Learn the error codes your client must handle: [errors](errors.md).
