<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Maintenance

Maintenance records of an item; out of service periods block bookings.

- [GET /api/v1/equipment/{itemId}/maintenance-records](#get-apiv1equipmentitemidmaintenance-records)
- [POST /api/v1/equipment/{itemId}/maintenance-records](#post-apiv1equipmentitemidmaintenance-records)

## GET /api/v1/equipment/{itemId}/maintenance-records

**Lists the maintenance records of an item, newest first.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| itemId | path | integer (int64) | yes | Identifier of the equipment item. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [MaintenanceRecordResponse](models.md#maintenancerecordresponse). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "id": 301,
    "maintenanceTypeCode": "repair",
    "startDate": "2026-12-04",
    "endDate": "2026-12-08",
    "takesOutOfService": true,
    "description": "Replace the lens cap and check the sensor.",
    "recordedByName": "Laura Bennett",
    "createdAt": "2026-12-04T09:14:00+00:00"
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
  "instance": "/api/v1/equipment/46/maintenance-records",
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
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Equipment item '46' was not found.",
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "resource.not_found",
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
  "instance": "/api/v1/equipment/46/maintenance-records",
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
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/equipment/{itemId}/maintenance-records

**Records maintenance. An out of service period with bookings returns 409 with "affectedBookings" until confirmed.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| itemId | path | integer (int64) | yes | Identifier of the equipment item. |

### Request body

Content type `application/json`, model [CreateMaintenanceRequest](models.md#createmaintenancerequest).

Example:

```json
{
  "maintenanceTypeCode": "repair",
  "startDate": "2026-12-04",
  "endDate": "2026-12-08",
  "takesOutOfService": true,
  "description": "Replace the lens cap and check the sensor.",
  "confirmCancellation": false
}
```

### Responses

| Status | Description |
|---|---|
| 201 | Created. Model [MaintenanceRecordResponse](models.md#maintenancerecordresponse). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 409 | Conflict. Error codes:<br>- `maintenance.confirmation_required`: Bookings exist in the maintenance period. Confirm to cancel them and notify the employees.<br>- `booking.item_under_maintenance`: The item is out of service for maintenance on some of the selected dates. |
| 422 | Business rule violated. Error codes:<br>- `maintenance.invalid_period`: The item is on loan in this period. Record the return first or choose later dates. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 201 (`application/json`):

```json
{
  "id": 301,
  "maintenanceTypeCode": "repair",
  "startDate": "2026-12-04",
  "endDate": "2026-12-08",
  "takesOutOfService": true,
  "description": "Replace the lens cap and check the sensor.",
  "recordedByName": "Laura Bennett",
  "createdAt": "2026-12-04T09:14:00+00:00"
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
  "instance": "/api/v1/equipment/46/maintenance-records",
  "errors": {
    "maintenanceTypeCode": [
      "The maintenance type does not exist."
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
  "instance": "/api/v1/equipment/46/maintenance-records",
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
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>404 resource.not_found</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Resource not found",
  "status": 404,
  "detail": "Equipment item '46' was not found.",
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 maintenance.confirmation_required</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Bookings exist in the maintenance period. Confirm to cancel them and notify the employees.",
  "instance": "/api/v1/equipment/46/maintenance-records",
  "affectedBookings": [
    {
      "bookingId": 1245,
      "startDate": "2026-12-01",
      "endDate": "2026-12-03",
      "status": "approved",
      "requesterName": "Emma Clarke"
    }
  ],
  "code": "maintenance.confirmation_required",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 booking.item_under_maintenance</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "The item is out of service for maintenance on some of the selected dates.",
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "booking.item_under_maintenance",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 maintenance.invalid_period</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item is on loan in this period. Record the return first or choose later dates.",
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "maintenance.invalid_period",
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
  "instance": "/api/v1/equipment/46/maintenance-records",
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
  "instance": "/api/v1/equipment/46/maintenance-records",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
