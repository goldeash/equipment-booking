# Concepts

## Resources

| Resource | Path | Description |
|---|---|---|
| Session | `/api/v1/auth/sessions` | Sign in, refresh and sign out |
| Current user | `/api/v1/me` | Profile, own bookings and notifications |
| Equipment item | `/api/v1/equipment` | A physical item with an inventory number, category, location, value, condition and features |
| Booked periods | `/api/v1/equipment/{id}/booked-periods` | When an item is not free, without the names of other employees |
| Booking | `/api/v1/bookings` | A request for one item for an inclusive date range, with its decision and loan |
| Decision | `/api/v1/bookings/{id}/decisions` | Approval or decline of a routed request by a manager |
| Loan | `/api/v1/bookings/{id}/loan` | Issue and return of the item of a booking |
| Approval queue | `/api/v1/approval-queue` | Routed requests of the manager's department |
| Approval assessment | `/api/v1/approval-assessments` | Decision log: one run of the approval route with every check |
| Maintenance record | `/api/v1/equipment/{itemId}/maintenance-records` | Inspection, repair, calibration or cleaning of an item |
| Category, location, department, feature | `/api/v1/categories`, `/locations`, `/departments`, `/features` | Reference data managed by administrators |
| Settings | `/api/v1/settings/approval` | Low value threshold, automatic approval, retention period, return time |
| User | `/api/v1/users` | Accounts, managed by administrators |
| Notification | `/api/v1/me/notifications` | In-app messages about decisions, reminders, overdue loans and cancellations |

## Booking lifecycle

A booking blocks its item from the moment it is requested until it is declined, cancelled or returned. Two blocking bookings of an item never overlap. An overdue loan blocks the item until it is returned, so the item cannot be booked for any later dates in the meantime.

```mermaid
stateDiagram-v2
    [*] --> requested: request created
    requested --> approved: approval by a manager or the AI assistant
    requested --> declined: decline by a manager (comment required)
    requested --> cancelled: cancelled by the requester, maintenance or no decision by the end of the start date
    approved --> requested: dates changed, routed again
    approved --> issued: item issued from the start date
    approved --> cancelled: cancelled by the requester, maintenance or not collected by the end date
    issued --> overdue: not returned at the return time of the end date
    issued --> returned: item returned
    overdue --> returned: item returned
    declined --> [*]
    cancelled --> [*]
    returned --> [*]
```

| Status | Blocks the item | Meaning |
|---|---|---|
| `requested` | yes | Waiting for the approval route or a manager |
| `approved` | yes | Approved; the item can be issued from the start date |
| `declined` | no | Declined by a manager with a comment |
| `cancelled` | no | Cancelled; `cancellation.code` says why: `by_requester`, `maintenance`, `request_expired` (no decision by the end of the start date) or `not_collected` (not issued by the end of the period) |
| `issued` | yes | The employee holds the item |
| `overdue` | yes, until returned | Not returned by the return time of the end date (18:00 local time by default) |
| `returned` | no | Returned with the recorded condition |

Only these transitions exist; the database rejects every other change. A change of dates is allowed for `requested` and `approved` bookings and always sends the booking through the approval route again.

Background jobs run once a day in the time zone of the organisation:

| Job | Time | Effect |
|---|---|---|
| Overdue detection | 5 minutes after the return time | `issued` loans past their due time become `overdue`; the employee and the administrators are notified |
| Return reminders | 09:00 | One reminder for every loan due tomorrow |
| Expiry | 00:10 | Requests not decided by the end of their start date and approved bookings not collected by the end of their period are cancelled |
| Retention | 03:00 | Personal data of loans returned longer ago than the retention period are anonymised |

## Approval route

Every new request and every change of dates runs the approval route. All fixed policy checks run, the results are stored with the compared values, and the request is approved automatically only if every check passes and the AI assistant confirms the purpose. Otherwise the request stays `requested` and appears in the approval queue of the department managers with every reason. The AI assistant never declines a request.

```mermaid
flowchart TD
    A[New request or changed dates] --> B{Policy checks}
    B -->|any check fails| R[Routed to the department manager<br>reasons: every failed check]
    B -->|all pass| C{AI purpose check}
    C -->|match| D[Approved automatically]
    C -->|no match| R2[Routed: purpose_not_confirmed]
    C -->|assistant not available| R3[Routed: assistant_unavailable]
```

| Check | Passes when | Routing reason when it fails |
|---|---|---|
| `organisation_auto_approval` | Automatic approval is switched on in the settings | `org_auto_approval_off` |
| `category_auto_approval` | Automatic approval is switched on for the category | `category_auto_approval_off` |
| `value_threshold` | The item value is below the low value threshold (500 EUR by default) | `high_value` |
| `not_specialised` | Neither the item nor its category is specialised | `specialised` |
| `max_duration` | The loan is not longer than the maximum loan days of the category | `duration_exceeded` |

The AI assistant is not connected in this version, so every request that passes the policy checks is routed with `assistant_unavailable`. The decision log (`GET /api/v1/approval-assessments`) shows every run with the values that were compared, for example `799.00` against the threshold `500.00`.

Managers decide requests of their own department in the queue (`GET /api/v1/approval-queue`, `POST /api/v1/bookings/{id}/decisions`); a decline needs a comment. A manager never decides an own request: it appears only in the queues of the other managers of the department. Before deciding, a manager may look at the return history of the requester (`GET /api/v1/bookings/{id}/requester-history`); the AI assistant never uses it.

## Items and maintenance

The effective status of an item is computed, not stored: `retired` when it has a retirement time, `out_of_service` while an out of service maintenance period is active, `no_free_dates` when blocking bookings, overdue loans and out of service maintenance take every day of the next 120 days, otherwise `available`. The catalogue lists items with `no_free_dates` after all other items. A maintenance record that takes an item out of service cannot overlap blocking bookings: the API answers `409 maintenance.confirmation_required` with the affected bookings, and the same request with `"confirmCancellation": true` cancels them with the reason `maintenance` and notifies the employees. A retired item cannot be booked or changed.
