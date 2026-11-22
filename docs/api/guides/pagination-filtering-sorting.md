# Pagination, filtering and sorting

## Pagination

Lists that can grow are paged with offset pagination. Short reference lists (categories, locations, departments, features, item conditions, maintenance types, booked periods, item history, maintenance records) return a plain array.

| Query parameter | Default | Range |
|---|---|---|
| `page` | `1` | 1 or more |
| `pageSize` | `20` | 1 to 100 |

Response:

```json
{
  "items": [ { "id": 46, "name": "Canon EOS R50" } ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 37,
  "totalPages": 2
}
```

A page after the last one returns an empty `items` array with the real `totalCount`. Out of range values return `400 validation.failed` on the catalogue, own bookings, loans, users and decision log; the approval queue and the notifications use the nearest allowed value instead. Request the next page until `page` equals `totalPages`; when data change between requests, items may move between pages.

| Paged list | Order |
|---|---|
| `GET /api/v1/equipment` | `sort` parameter, by name when omitted |
| `GET /api/v1/me/bookings` | Newest start date first |
| `GET /api/v1/me/notifications` | Newest first |
| `GET /api/v1/approval-queue` | Oldest request first |
| `GET /api/v1/approval-assessments` | Newest assessment first |
| `GET /api/v1/loans` | Ready loans by start date, issued and overdue loans by end date |
| `GET /api/v1/users` | By full name |

## Filtering

| Endpoint | Filters |
|---|---|
| `GET /api/v1/equipment` | `q` (full text search in the name and the description, and a partial match of the name or the inventory number), `categoryId`, `locationId`, `featureIds` (repeat for several; the item must have all), `availableFrom` and `availableTo` together (free for the whole inclusive range), `includeRetired` (administrators only) |
| `GET /api/v1/equipment/{id}/booked-periods` | `from`, `to` (both required; `to` not before `from` and at most 366 days after it) |
| `GET /api/v1/me/bookings` | `status` |
| `GET /api/v1/me/notifications` | `unreadOnly` |
| `GET /api/v1/loans` | `state`: `ready`, `active` (default) or `overdue` |
| `GET /api/v1/approval-assessments` | `outcome`, `from`, `to` |
| `GET /api/v1/users` | `q` (name or e-mail), `role`, `departmentId` |

Example: free wireless cameras for three days, second page of ten (category 3 is Cameras and feature 6 is Wireless in the demo data):

```
GET /api/v1/equipment?categoryId=3&featureIds=6&availableFrom=2026-12-01&availableTo=2026-12-03&page=2&pageSize=10
```

## Sorting

The catalogue accepts `sort` with `name`, `inventoryNumber` or `value`; a leading `-` sorts descending, for example `sort=-value` for the most valuable items first. Other lists have the fixed order shown above.
