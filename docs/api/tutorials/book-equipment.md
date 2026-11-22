# Tutorial: book equipment from request to return

This tutorial walks through the main workflow with three demo users: Emma Clarke (employee, Engineering) requests a camera, Daniel Hughes (manager, Engineering) approves it, Laura Bennett (administrator) issues it and records its return. Along the way you meet the overlap rule, the approval route and the error format.

You need the API running with the demo data ([getting started](../guides/getting-started.md)), `curl` and a Bash shell (Git Bash on Windows works). The date commands use GNU `date` as in Git Bash and Linux; on macOS write `date -v+2d +%F` instead of `date -d "+2 days" +%F`. Every step was run against the API; identifiers in your responses differ. The responses below are formatted and shortened with `...`; the same requests are in [examples/booking-workflow.http](../examples/booking-workflow.http).

## Step 1. Prepare the shell

```bash
BASE=http://localhost:5186/api/v1
START=$(date +%F)
END=$(date -d "+2 days" +%F)
read -s -p "Demo password: " PASSWORD; echo

# Signs in, keeps the refresh cookie in <name>.cookies and prints the access token.
sign_in() {
  curl -s -c "$1.cookies" -X POST "$BASE/auth/sessions" -H "Content-Type: application/json" \
    -d "{\"email\":\"$1@company.example\",\"password\":\"$PASSWORD\"}" \
    | sed -E 's/.*"accessToken":"([^"]+)".*/\1/'
}
```

The booking starts today, so the item can be issued in step 7.

## Step 2. Sign in as the employee

```bash
EMPLOYEE=$(sign_in employee)
curl -s "$BASE/me" -H "Authorization: Bearer $EMPLOYEE"
```

```json
{
  "id": 11,
  "email": "employee@company.example",
  "fullName": "Emma Clarke",
  "role": "employee",
  "departmentId": 1,
  "departmentName": "Engineering",
  "privacyNoticeAcknowledged": true
}
```

## Step 3. Find a free camera

Search the catalogue for cameras that are free on every day of the range:

```bash
curl -s -G "$BASE/equipment" -H "Authorization: Bearer $EMPLOYEE" \
  --data-urlencode "q=camera" \
  --data-urlencode "availableFrom=$START" \
  --data-urlencode "availableTo=$END" \
  --data-urlencode "sort=value" \
  --data-urlencode "pageSize=3" > search.json
ITEM=$(sed -E 's/.*"items":\[\{"id":([0-9]+).*/\1/' search.json)
cat search.json
```

```json
{
  "items": [
    {
      "id": 37,
      "inventoryNumber": "EQ-CAM-011",
      "name": "GoPro HERO12 Black",
      "categoryName": "Cameras",
      "locationName": "Floor 2 equipment cabinet",
      "value": 449.00,
      "conditionCode": "good",
      "status": "available",
      "isSpecialised": false,
      "features": ["4K", "Outdoor use", "Rechargeable", "Waterproof"],
      ...
    },
    ...
  ],
  "page": 1,
  "pageSize": 3,
  "totalCount": 9,
  "totalPages": 3
}
```

Before a person picks dates, a client shows when the item is taken:

```bash
curl -s "$BASE/equipment/$ITEM/booked-periods?from=$START&to=$(date -d "+30 days" +%F)" -H "Authorization: Bearer $EMPLOYEE"
```

```json
[
  { "startDate": "2026-11-26", "endDate": "2026-11-29", "kind": "booking" },
  { "startDate": "2026-12-03", "endDate": "2026-12-05", "kind": "booking" }
]
```

## Step 4. Request the camera

```bash
curl -s -X POST "$BASE/bookings" -H "Authorization: Bearer $EMPLOYEE" -H "Content-Type: application/json" \
  -d "{\"equipmentItemId\":$ITEM,\"startDate\":\"$START\",\"endDate\":\"$END\",\"purpose\":\"Recording a customer interview for the case study\"}" > booking.json
BOOKING=$(sed -E 's/^\{"id":([0-9]+).*/\1/' booking.json)
cat booking.json
```

Response `201 Created`:

```json
{
  "id": 3478,
  "item": { "id": 37, "inventoryNumber": "EQ-CAM-011", "name": "GoPro HERO12 Black", "categoryName": "Cameras" },
  "requesterName": "Emma Clarke",
  "startDate": "2026-11-22",
  "endDate": "2026-11-24",
  "status": "requested",
  "cancellation": null,
  "decision": null,
  "loan": null,
  "routing": {
    "outcome": "routed",
    "purposeResult": "unavailable",
    "reasons": ["assistant_unavailable"],
    "summary": null,
    "assessedAt": "2026-11-22T09:36:57.92956+00:00"
  },
  "canCancel": true,
  "canChangeDates": true,
  ...
}
```

The approval route ran at once: every policy check passed (the camera costs less than the 500 EUR threshold, the category is not specialised, three days are within the limit), but the AI assistant is not connected, so the request was routed to the department manager with the reason `assistant_unavailable`. A camera above the threshold would be routed with `high_value` instead.

## Step 5. See the overlap rule

The booking now blocks the dates. The same request again is rejected:

```bash
curl -s -X POST "$BASE/bookings" -H "Authorization: Bearer $EMPLOYEE" -H "Content-Type: application/json" \
  -d "{\"equipmentItemId\":$ITEM,\"startDate\":\"$START\",\"endDate\":\"$END\",\"purpose\":\"Second request\"}"
```

Response `409 Conflict`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is already booked for some of the selected dates.",
  "instance": "/api/v1/bookings",
  "conflictingPeriods": [ { "startDate": "2026-11-22", "endDate": "2026-11-24" } ],
  "code": "booking.overlap",
  "traceId": "..."
}
```

A client shows `conflictingPeriods` and lets the person choose other dates. See [errors](../guides/errors.md) for every code.

## Step 6. Approve as the manager

```bash
MANAGER=$(sign_in manager)
curl -s "$BASE/approval-queue?pageSize=100" -H "Authorization: Bearer $MANAGER" | grep -o "\"bookingId\":$BOOKING"
curl -s "$BASE/bookings/$BOOKING/requester-history" -H "Authorization: Bearer $MANAGER"
```

The request is in the queue; the return history helps the manager decide:

```json
{ "requesterId": 11, "requesterName": "Emma Clarke", "loanCount": 46, "lateReturnCount": 5, "lastLateReturnAt": "2026-11-04T17:00:00+00:00" }
```

```bash
curl -s -X POST "$BASE/bookings/$BOOKING/decisions" -H "Authorization: Bearer $MANAGER" -H "Content-Type: application/json" \
  -d '{"outcome":"approved","comment":"Approved for the customer interview."}'
```

Response `200 OK`:

```json
{
  "id": 3478,
  "status": "approved",
  "decision": {
    "source": "manager",
    "outcome": "approved",
    "decidedByName": "Daniel Hughes",
    "comment": "Approved for the customer interview.",
    "decidedAt": "2026-11-22T09:37:14.402322+00:00"
  },
  ...
}
```

A decline needs a comment: `{"outcome":"declined"}` alone returns `400 validation.failed` with `errors.comment`. A manager cannot decide an own request (`422 booking.own_request`).

The employee is notified:

```bash
curl -s "$BASE/me/notifications?unreadOnly=true&pageSize=1" -H "Authorization: Bearer $EMPLOYEE"
```

```json
{
  "items": [
    {
      "type": "request_approved",
      "title": "Request approved",
      "body": "Your request for GoPro HERO12 Black (2026-11-22 to 2026-11-24) was approved by Daniel Hughes. Comment: Approved for the customer interview.",
      "bookingId": 3478,
      "readAt": null,
      ...
    }
  ],
  ...
}
```

## Step 7. Issue the item as the administrator

The employee is not allowed to do this:

```bash
curl -s -o /dev/null -w "%{http_code}\n" -X POST "$BASE/bookings/$BOOKING/loan" -H "Authorization: Bearer $EMPLOYEE"
```

```
403
```

The administrator issues it:

```bash
ADMIN=$(sign_in admin)
curl -s -X POST "$BASE/bookings/$BOOKING/loan" -H "Authorization: Bearer $ADMIN"
```

Response `200 OK`:

```json
{
  "id": 3478,
  "status": "issued",
  "loan": {
    "issuedAt": "2026-11-22T09:37:15.695721+00:00",
    "dueAt": "2026-11-24T16:00:00+00:00",
    "returnedAt": null,
    "returnConditionCode": null,
    "returnComment": null
  },
  "canCancel": false,
  "canChangeDates": false,
  ...
}
```

`dueAt` is the end date at the return time of the organisation (18:00 in Vilnius, 16:00 UTC in winter). If the item is not back by then, the daily job marks the booking `overdue` and notifies the employee and the administrators.

## Step 8. Record the return

Laura records that the camera came back in good condition. A return with the condition `damaged` also needs a comment that describes the damage:

```bash
curl -s -X PUT "$BASE/bookings/$BOOKING/loan/return" -H "Authorization: Bearer $ADMIN" -H "Content-Type: application/json" \
  -d '{"conditionCode":"good","comment":null}'
```

Response `200 OK`:

```json
{
  "id": 3478,
  "status": "returned",
  "loan": {
    "issuedAt": "2026-11-22T09:37:15.695721+00:00",
    "dueAt": "2026-11-24T16:00:00+00:00",
    "returnedAt": "2026-11-22T09:37:16.067906+00:00",
    "returnConditionCode": "good",
    "returnComment": null
  },
  ...
}
```

The dates are free again, and the item history shows the loan:

```bash
curl -s "$BASE/equipment/$ITEM/history" -H "Authorization: Bearer $ADMIN"
```

## Step 9. Renew and end the session

When an access token expires after 15 minutes, renew it with the cookie and sign out at the end:

```bash
curl -s -b employee.cookies -c employee.cookies -X POST "$BASE/auth/sessions/refresh" | sed -E 's/.*"accessTokenExpiresAt":"([^"]+)".*/\1/'
curl -s -o /dev/null -w "%{http_code}\n" -b employee.cookies -X DELETE "$BASE/auth/sessions/current"
curl -s -b employee.cookies -X POST "$BASE/auth/sessions/refresh"
```

The refresh returns a new expiry time, the sign out returns `204`, and the old cookie no longer works. The last call is shown only to demonstrate this: a revoked refresh token that is presented again counts as reuse, so the API also ends every other session of Emma ([authentication](../guides/authentication.md)). A real client deletes the cookie at sign out and never sends it again.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Authentication failed",
  "status": 401,
  "detail": "The session has expired. Please sign in again.",
  "instance": "/api/v1/auth/sessions/refresh",
  "code": "auth.invalid_refresh_token",
  "traceId": "..."
}
```

Clean up the files of the tutorial with `rm -f search.json booking.json *.cookies`.

## What you have used

| Concept | Where to read more |
|---|---|
| Bearer tokens, refresh cookie, roles | [Authentication](../guides/authentication.md) |
| Booking statuses and the approval route | [Concepts](../guides/concepts.md) |
| Problem details and error codes | [Errors](../guides/errors.md) |
| Paging and filters of the catalogue | [Pagination, filtering and sorting](../guides/pagination-filtering-sorting.md) |
| Every endpoint and model | [Reference](../reference/README.md) |
