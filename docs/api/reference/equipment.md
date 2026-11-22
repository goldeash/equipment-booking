<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Equipment

Catalogue search, item details, booked periods and item history; administrators manage items.

- [GET /api/v1/equipment](#get-apiv1equipment)
- [POST /api/v1/equipment](#post-apiv1equipment)
- [GET /api/v1/equipment/{id}](#get-apiv1equipmentid)
- [PUT /api/v1/equipment/{id}](#put-apiv1equipmentid)
- [GET /api/v1/equipment/{id}/booked-periods](#get-apiv1equipmentidbooked-periods)
- [GET /api/v1/equipment/{id}/history](#get-apiv1equipmentidhistory)
- [POST /api/v1/equipment/{id}/retirement](#post-apiv1equipmentidretirement)

## GET /api/v1/equipment

**Searches the catalogue by keyword and filters it by category, location, features and availability.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| q | query | string | no | Optional keyword, up to 100 characters: full text search in the name and the description, and a partial match of the name or the inventory number. |
| categoryId | query | integer (int64) | no | Optional category filter. |
| locationId | query | integer (int64) | no | Optional location filter. |
| featureIds | query | array of integer (int64) | no | Optional features; an item must have all of them. Repeat the parameter for several features. |
| availableFrom | query | string (date) | no | First day of a range in which the item must be free; requires availableTo. |
| availableTo | query | string (date) | no | Last day (inclusive) of a range in which the item must be free; requires availableFrom. |
| includeRetired | query | boolean | no | Administrators may include retired items. |
| sort | query | string | no | name, inventoryNumber or value; prefix with "-" for descending order. |
| page | query | integer (int32) | no | Page number, starting at 1. |
| pageSize | query | integer (int32) | no | Number of items per page, 1 to 100. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [PagedResultOfEquipmentListItem](models.md#pagedresultofequipmentlistitem). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "items": [
    {
      "id": 46,
      "inventoryNumber": "EQ-CAM-003",
      "name": "Canon EOS R50",
      "categoryId": 3,
      "categoryName": "Cameras",
      "locationId": 1,
      "locationName": "Main storage room",
      "value": 799,
      "conditionCode": "good",
      "status": "available",
      "isSpecialised": false,
      "features": [
        "4K",
        "Wireless",
        "Zoom lens"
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
  "instance": "/api/v1/equipment",
  "errors": {
    "availableTo": [
      "Both 'availableFrom' and 'availableTo' must be given."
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
  "instance": "/api/v1/equipment",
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
  "instance": "/api/v1/equipment",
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
  "instance": "/api/v1/equipment",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/equipment

**Adds an item to the catalogue with the status Available.**

Requires the role administrator.

### Request body

Content type `application/json`, model [SaveEquipmentRequest](models.md#saveequipmentrequest).

Example:

```json
{
  "inventoryNumber": "EQ-CAM-021",
  "name": "Canon EOS R50",
  "description": "Mirrorless camera for interviews and events.",
  "categoryId": 3,
  "locationId": 1,
  "value": 799,
  "conditionCode": "new",
  "isSpecialised": false,
  "featureIds": [
    1,
    6,
    12
  ]
}
```

### Responses

| Status | Description |
|---|---|
| 201 | Created. Model [EquipmentDetails](models.md#equipmentdetails). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 409 | Conflict. Error codes:<br>- `equipment.duplicate_inventory_number`: An item with this inventory number already exists. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 201 (`application/json`):

```json
{
  "id": 46,
  "inventoryNumber": "EQ-CAM-003",
  "name": "Canon EOS R50",
  "description": "Canon EOS R50 from the cameras pool. 4K, Zoom lens, Wireless.",
  "category": {
    "id": 3,
    "name": "Cameras",
    "maxLoanDays": 7,
    "usageGuidelines": "Recording interviews, events and product photos for work.",
    "isSpecialised": false
  },
  "location": {
    "id": 1,
    "name": "Main storage room"
  },
  "value": 799,
  "conditionCode": "good",
  "status": "available",
  "isSpecialised": false,
  "features": [
    {
      "id": 1,
      "name": "4K"
    },
    {
      "id": 6,
      "name": "Wireless"
    },
    {
      "id": 12,
      "name": "Zoom lens"
    }
  ],
  "retiredAt": null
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
  "instance": "/api/v1/equipment",
  "errors": {
    "conditionCode": [
      "'Condition Code' must be one of: new, good, fair, damaged."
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
  "instance": "/api/v1/equipment",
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
  "instance": "/api/v1/equipment",
  "code": "access.forbidden",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 equipment.duplicate_inventory_number</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "An item with this inventory number already exists.",
  "instance": "/api/v1/equipment",
  "code": "equipment.duplicate_inventory_number",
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
  "instance": "/api/v1/equipment",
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
  "instance": "/api/v1/equipment",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/equipment/{id}

**Returns the card of an item.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the equipment item. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [EquipmentDetails](models.md#equipmentdetails). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "id": 46,
  "inventoryNumber": "EQ-CAM-003",
  "name": "Canon EOS R50",
  "description": "Canon EOS R50 from the cameras pool. 4K, Zoom lens, Wireless.",
  "category": {
    "id": 3,
    "name": "Cameras",
    "maxLoanDays": 7,
    "usageGuidelines": "Recording interviews, events and product photos for work.",
    "isSpecialised": false
  },
  "location": {
    "id": 1,
    "name": "Main storage room"
  },
  "value": 799,
  "conditionCode": "good",
  "status": "available",
  "isSpecialised": false,
  "features": [
    {
      "id": 1,
      "name": "4K"
    },
    {
      "id": 6,
      "name": "Wireless"
    },
    {
      "id": 12,
      "name": "Zoom lens"
    }
  ],
  "retiredAt": null
}
```

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/equipment/46",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/equipment/46",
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
  "instance": "/api/v1/equipment/46",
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
  "instance": "/api/v1/equipment/46",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## PUT /api/v1/equipment/{id}

**Updates an item.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the equipment item. |

### Request body

Content type `application/json`, model [SaveEquipmentRequest](models.md#saveequipmentrequest).

Example:

```json
{
  "inventoryNumber": "EQ-CAM-021",
  "name": "Canon EOS R50",
  "description": "Mirrorless camera for interviews and events.",
  "categoryId": 3,
  "locationId": 1,
  "value": 799,
  "conditionCode": "new",
  "isSpecialised": false,
  "featureIds": [
    1,
    6,
    12
  ]
}
```

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model [EquipmentDetails](models.md#equipmentdetails). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 409 | Conflict. Error codes:<br>- `equipment.duplicate_inventory_number`: An item with this inventory number already exists.<br>- `concurrency.conflict`: The resource was changed by another request. Reload it and try again. |
| 422 | Business rule violated. Error codes:<br>- `equipment.retired`: The item is retired and can no longer be changed or booked. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
{
  "id": 46,
  "inventoryNumber": "EQ-CAM-003",
  "name": "Canon EOS R50",
  "description": "Canon EOS R50 from the cameras pool. 4K, Zoom lens, Wireless.",
  "category": {
    "id": 3,
    "name": "Cameras",
    "maxLoanDays": 7,
    "usageGuidelines": "Recording interviews, events and product photos for work.",
    "isSpecialised": false
  },
  "location": {
    "id": 1,
    "name": "Main storage room"
  },
  "value": 799,
  "conditionCode": "good",
  "status": "available",
  "isSpecialised": false,
  "features": [
    {
      "id": 1,
      "name": "4K"
    },
    {
      "id": 6,
      "name": "Wireless"
    },
    {
      "id": 12,
      "name": "Zoom lens"
    }
  ],
  "retiredAt": null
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
  "instance": "/api/v1/equipment/46",
  "errors": {
    "conditionCode": [
      "'Condition Code' must be one of: new, good, fair, damaged."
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
  "instance": "/api/v1/equipment/46",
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
  "instance": "/api/v1/equipment/46",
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
  "instance": "/api/v1/equipment/46",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 equipment.duplicate_inventory_number</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "An item with this inventory number already exists.",
  "instance": "/api/v1/equipment/46",
  "code": "equipment.duplicate_inventory_number",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>409 concurrency.conflict</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Concurrent update",
  "status": 409,
  "detail": "The resource was changed by another request. Reload it and try again.",
  "instance": "/api/v1/equipment/46",
  "code": "concurrency.conflict",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 equipment.retired</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item is retired and can no longer be changed or booked.",
  "instance": "/api/v1/equipment/46",
  "code": "equipment.retired",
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
  "instance": "/api/v1/equipment/46",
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
  "instance": "/api/v1/equipment/46",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/equipment/{id}/booked-periods

**Returns the periods in which the item is booked or out of service, without names of employees.**

Requires a signed in user.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the equipment item. |
| from | query | string (date) | yes | First day of the range. |
| to | query | string (date) | yes | Last day of the range (inclusive), not before from and at most 366 days after it. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [BookedPeriod](models.md#bookedperiod). |
| 400 | Bad request. Error codes:<br>- `validation.failed`: One or more fields are invalid. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "startDate": "2026-12-01",
    "endDate": "2026-12-03",
    "kind": "booking"
  }
]
```

<details><summary>400 validation.failed</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "detail": "One or more fields are invalid.",
  "instance": "/api/v1/equipment/46/booked-periods",
  "errors": {
    "to": [
      "The range must not exceed 366 days."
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
  "instance": "/api/v1/equipment/46/booked-periods",
  "code": "auth.unauthorized",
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
  "instance": "/api/v1/equipment/46/booked-periods",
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
  "instance": "/api/v1/equipment/46/booked-periods",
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
  "instance": "/api/v1/equipment/46/booked-periods",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## GET /api/v1/equipment/{id}/history

**Returns the loans, condition changes and maintenance of an item in date order.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the equipment item. |

### Responses

| Status | Description |
|---|---|
| 200 | OK. Model array of [EquipmentHistoryEvent](models.md#equipmenthistoryevent). |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

Example response 200 (`application/json`):

```json
[
  {
    "occurredAt": "2026-12-01T08:30:00+00:00",
    "kind": "issued",
    "summary": "Issued to Emma Clarke for 2026-12-01 to 2026-12-03",
    "bookingId": 1245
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
  "instance": "/api/v1/equipment/46/history",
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
  "instance": "/api/v1/equipment/46/history",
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
  "instance": "/api/v1/equipment/46/history",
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
  "instance": "/api/v1/equipment/46/history",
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
  "instance": "/api/v1/equipment/46/history",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

## POST /api/v1/equipment/{id}/retirement

**Retires an item that has no current or future bookings; its history is kept.**

Requires the role administrator.

### Parameters

| Name | In | Type | Required | Description |
|---|---|---|---|---|
| id | path | integer (int64) | yes | Identifier of the equipment item. |

### Responses

| Status | Description |
|---|---|
| 204 | No content. |
| 401 | Unauthorized. Error codes:<br>- `auth.unauthorized` |
| 403 | Forbidden. Error codes:<br>- `access.forbidden` |
| 404 | Not found. Error codes:<br>- `resource.not_found`: Equipment item '46' was not found. |
| 422 | Business rule violated. Error codes:<br>- `equipment.has_future_bookings`: The item has current or future bookings or an overdue loan. Cancel or complete them before retiring the item.<br>- `equipment.retired`: The item is retired and can no longer be changed or booked. |
| 429 | Too many requests. Error codes:<br>- `request.rate_limited`: The request limit was exceeded. Wait a minute and try again. |
| 500 | Unexpected error. Error codes:<br>- `server.unexpected`: An unexpected error occurred. |

<details><summary>401 auth.unauthorized</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "instance": "/api/v1/equipment/46/retirement",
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
  "instance": "/api/v1/equipment/46/retirement",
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
  "instance": "/api/v1/equipment/46/retirement",
  "code": "resource.not_found",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 equipment.has_future_bookings</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item has current or future bookings or an overdue loan. Cancel or complete them before retiring the item.",
  "instance": "/api/v1/equipment/46/retirement",
  "code": "equipment.has_future_bookings",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>

<details><summary>422 equipment.retired</summary>

Content type `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "Business rule violated",
  "status": 422,
  "detail": "The item is retired and can no longer be changed or booked.",
  "instance": "/api/v1/equipment/46/retirement",
  "code": "equipment.retired",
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
  "instance": "/api/v1/equipment/46/retirement",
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
  "instance": "/api/v1/equipment/46/retirement",
  "code": "server.unexpected",
  "traceId": "0f8fad5bd9cb469fa165700aba2e1b8c"
}
```

</details>
