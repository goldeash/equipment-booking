<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->

# Models

Request and response models of the API with the meaning, type and constraints of every property.

## ApprovalQueueItem

Routed request waiting for a decision of the department manager.

| Property | Type | Required | Description |
|---|---|---|---|
| bookingId | integer (int64) | yes | Identifier of the routed booking. |
| item | [BookingItemInfo](models.md#bookingiteminfo) | yes | Requested item. |
| itemValue | number (double) | yes | Replacement value of the item in EUR. |
| requesterId | integer (int64) | yes | Identifier of the employee who made the request. |
| requesterName | string | yes | Full name of the employee. |
| startDate | string (date) | yes | First day of the booking. |
| endDate | string (date) | yes | Last day of the booking (inclusive). |
| purpose | string | yes | Purpose stated by the employee. |
| reasons | array of [RoutingReasonInfo](models.md#routingreasoninfo) | yes | Every reason why the request was routed to the manager. |
| summary | string, nullable | yes | Short summary prepared by the AI assistant; null while no assistant is connected. |
| requestedAt | string (date-time) | yes | When the request was made (UTC). |

Example:

```json
{
  "bookingId": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "itemValue": 799,
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "reasons": [
    {
      "code": "high_value",
      "name": "The item is high value"
    }
  ],
  "summary": null,
  "requestedAt": "2026-11-23T09:14:00+00:00"
}
```

## ApprovalSettingsResponse

Organisation wide approval settings.

| Property | Type | Required | Description |
|---|---|---|---|
| lowValueThreshold | number (double) | yes | Items with a value equal to or above it are high value and always go to a manager (EUR). |
| autoApprovalEnabled | boolean | yes | Organisation wide switch for automatic approval. |
| retentionDays | integer (int32) | yes | Days after the return after which the personal data of a loan are anonymised. |
| returnTime | string | yes | Local time on the end date by which items must be returned (HH:mm:ss). |
| timeZone | string | yes | IANA time zone of the organisation, for example Europe/Vilnius. |

Example:

```json
{
  "lowValueThreshold": 500,
  "autoApprovalEnabled": true,
  "retentionDays": 365,
  "returnTime": "18:00:00",
  "timeZone": "Europe/Vilnius"
}
```

## AssessmentCheckInfo

Result of one policy check with the compared values, for example the item value and the threshold.

| Property | Type | Required | Description |
|---|---|---|---|
| code | string | yes | Code of the policy check: organisation_auto_approval, category_auto_approval, value_threshold, not_specialised or max_duration. Allowed values: `organisation_auto_approval`, `category_auto_approval`, `value_threshold`, `not_specialised`, `max_duration`. |
| name | string | yes | Description of the check. |
| passed | boolean | yes | Whether the check passed. |
| observedValue | number (double), nullable | yes | Value of the request that was compared: the item value in EUR or the loan length in days; null for switches and flags. |
| limitValue | number (double), nullable | yes | Limit in force at the time of the assessment: the low value threshold or the maximum loan days; null for switches and flags. |

Example:

```json
{
  "code": "value_threshold",
  "name": "The item value is below the low value threshold",
  "passed": false,
  "observedValue": 799,
  "limitValue": 500
}
```

## AssessmentLogEntry

One run of the approval route in the decision log.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the assessment. |
| bookingId | integer (int64) | yes | Assessed booking. |
| itemName | string | yes | Name of the requested item. |
| inventoryNumber | string | yes | Inventory number of the requested item. |
| assessedAt | string (date-time) | yes | When the approval route ran (UTC). |
| checks | array of [AssessmentCheckInfo](models.md#assessmentcheckinfo) | yes | Result of every policy check with the compared values. |
| purposeResult | string | yes | Result of the purpose check: pending, match, no_match, unavailable or not_run. Allowed values: `pending`, `match`, `no_match`, `unavailable`, `not_run`. |
| outcome | string | yes | Outcome of the approval route: pending, approved or routed. Allowed values: `pending`, `approved`, `routed`. |
| reasons | array of string | yes | Codes of the routing reasons derived from the failed checks and the purpose result. |

Example:

```json
{
  "id": 881,
  "bookingId": 1245,
  "itemName": "Canon EOS R50",
  "inventoryNumber": "EQ-CAM-003",
  "assessedAt": "2026-11-23T09:14:01+00:00",
  "checks": [
    {
      "code": "category_auto_approval",
      "name": "Automatic approval is switched on for the category",
      "passed": true,
      "observedValue": null,
      "limitValue": null
    },
    {
      "code": "max_duration",
      "name": "The loan does not exceed the maximum duration of the category",
      "passed": true,
      "observedValue": 3,
      "limitValue": 7
    },
    {
      "code": "not_specialised",
      "name": "Neither the item nor its category is specialised",
      "passed": true,
      "observedValue": null,
      "limitValue": null
    },
    {
      "code": "organisation_auto_approval",
      "name": "Automatic approval is switched on for the organisation",
      "passed": true,
      "observedValue": null,
      "limitValue": null
    },
    {
      "code": "value_threshold",
      "name": "The item value is below the low value threshold",
      "passed": false,
      "observedValue": 799,
      "limitValue": 500
    }
  ],
  "purposeResult": "not_run",
  "outcome": "routed",
  "reasons": [
    "high_value"
  ]
}
```

## AssistantItemReference

Catalogue item that the assistant looked up while answering, shown as a link next to the reply.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the item. |
| inventoryNumber | string | yes | Inventory number. |
| name | string | yes | Name of the item. |
| categoryName | string | yes | Category of the item. |

Example:

```json
{
  "id": 46,
  "inventoryNumber": "EQ-CAM-003",
  "name": "Canon EOS R50",
  "categoryName": "Cameras"
}
```

## AssistantMessage

One message of the conversation with the assistant.

| Property | Type | Required | Description |
|---|---|---|---|
| role | string | yes | user for messages of the employee, assistant for earlier replies of the assistant. Allowed values: `user`, `assistant`. |
| content | string | yes | Text of the message: up to 1000 characters for the user, up to 4000 for the assistant. |

Example:

```json
{
  "role": "user",
  "content": "I need a camera for a customer interview from 1 to 3 December"
}
```

## AssistantMetricsResponse

Usage of the assistant since the start of the running API instance.

| Property | Type | Required | Description |
|---|---|---|---|
| since | string (date-time) | yes | Start of the counting (start of the API instance). |
| messages | integer (int64) | yes | Messages received, including rejected ones. |
| answered | integer (int64) | yes | Messages answered by a model. |
| refused | integer (int64) | yes | Messages rejected by the injection filter or the guard model. |
| failed | integer (int64) | yes | Messages that no model could answer. |
| fallbackAnswers | integer (int64) | yes | Answers given by the fallback model. |
| correctedAnswers | integer (int64) | yes | Answers whose draft failed the check against the database and was written again. |
| unresolvedAnswers | integer (int64) | yes | Corrected answers that still failed the check; names were fixed by the server and a warning was added. |
| averageResponseMilliseconds | integer (int64) | yes | Average time to answer, in milliseconds. |
| maxResponseMilliseconds | integer (int64) | yes | Longest time to answer, in milliseconds. |
| inputTokens | integer (int64) | yes | Prompt tokens used. |
| outputTokens | integer (int64) | yes | Completion tokens used. |
| toolCalls | map of integer (int64) | yes | Calls per tool, most used first. |
| purposeChecks | map of integer (int64) | yes | Purpose checks of requests by result: match, no_match or unavailable. |

Example:

```json
{
  "since": "2026-11-23T09:14:00+00:00",
  "messages": 42,
  "answered": 38,
  "refused": 3,
  "failed": 1,
  "fallbackAnswers": 2,
  "correctedAnswers": 4,
  "unresolvedAnswers": 0,
  "averageResponseMilliseconds": 1840,
  "maxResponseMilliseconds": 6210,
  "inputTokens": 61200,
  "outputTokens": 9300,
  "toolCalls": {
    "search_catalogue": 35,
    "get_item_details": 14,
    "get_booked_periods": 9,
    "list_categories": 4,
    "list_locations_and_features": 1
  },
  "purposeChecks": {
    "match": 12,
    "no_match": 5,
    "unavailable": 1
  }
}
```

## AssistantReply

Reply of the assistant.

| Property | Type | Required | Description |
|---|---|---|---|
| reply | string | yes | Text of the reply in Markdown. |
| outcome | string | yes | answered when the model replied, refused when the message was rejected before it reached the model. Allowed values: `answered`, `refused`. |
| items | array of [AssistantItemReference](models.md#assistantitemreference) | yes | Existing catalogue items whose inventory numbers the reply names, in the order of the text, at most 6, for links in the user interface. |
| toolsUsed | array of string | yes | Names of the tools the model called to answer, in order. |
| model | string, nullable | yes | Model that produced the reply; null for a refusal. |
| usedFallback | boolean | yes | True when the primary model was unavailable and the fallback model answered. |
| availableFrom | string (date), nullable | yes | First day of the range the assistant searched for, to prefill the booking form; null when it searched without dates. |
| availableTo | string (date), nullable | yes | Last day of that range, inclusive. |

Example:

```json
{
  "reply": "These cameras are free from 1 to 3 December:\n\n- **Canon EOS R50** (EQ-CAM-003): 4K video and a wireless microphone input, good for interviews.\n\nOpen the item to send a request; cameras can be borrowed for up to 7 days.",
  "outcome": "answered",
  "items": [
    {
      "id": 46,
      "inventoryNumber": "EQ-CAM-003",
      "name": "Canon EOS R50",
      "categoryName": "Cameras"
    }
  ],
  "toolsUsed": [
    "search_catalogue",
    "get_item_details"
  ],
  "model": "openai/gpt-oss-120b",
  "usedFallback": false,
  "availableFrom": "2026-12-01",
  "availableTo": "2026-12-03"
}
```

## AssistantRequest

Conversation sent to the assistant; the last message is the new question of the user.

| Property | Type | Required | Description |
|---|---|---|---|
| messages | array of [AssistantMessage](models.md#assistantmessage) | yes | Messages of the conversation in order, 1 to 20; the last one has the role user. |

Example:

```json
{
  "messages": [
    {
      "role": "user",
      "content": "I need a camera for a customer interview from 1 to 3 December"
    }
  ]
}
```

## BookedPeriod

Period in which the item is not free; never contains the names of other employees (US-04). An overdue loan and a maintenance period without a known end have no end date: the item stays blocked until it is returned or the maintenance ends.

| Property | Type | Required | Description |
|---|---|---|---|
| startDate | string (date) | yes | First day of the period. |
| endDate | string (date), nullable | yes | Last day of the period (inclusive); null while the end is unknown, for an overdue loan or open maintenance. |
| kind | string | yes | booking, maintenance or overdue. Allowed values: `booking`, `maintenance`, `overdue`. |

Example:

```json
{
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "kind": "booking"
}
```

## BookingDetails

Booking with its decision, loan, latest approval assessment and cancellation reason.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the booking. |
| item | [BookingItemInfo](models.md#bookingiteminfo) | yes | Booked item. |
| requesterId | integer (int64), nullable | yes | Identifier of the requester; null after anonymisation. |
| requesterName | string, nullable | yes | Full name of the requester; null after anonymisation. |
| startDate | string (date) | yes | First day of the booking. |
| endDate | string (date) | yes | Last day of the booking (inclusive). |
| purpose | string | yes | Purpose stated by the employee. |
| status | string | yes | requested, approved, declined, cancelled, issued, returned or overdue. Allowed values: `requested`, `approved`, `declined`, `cancelled`, `issued`, `returned`, `overdue`. |
| cancellation | [CancellationInfo](models.md#cancellationinfo), nullable | yes | Why the booking was cancelled; null unless the status is cancelled. |
| decision | [DecisionInfo](models.md#decisioninfo), nullable | yes | Current decision on the request; null while it waits for a decision. |
| loan | [LoanInfo](models.md#loaninfo), nullable | yes | Issue and return of the item; null before the item is issued. |
| routing | [RoutingInfo](models.md#routinginfo), nullable | yes | Latest run of the approval route. |
| createdAt | string (date-time) | yes | When the request was made (UTC). |
| canCancel | boolean | yes | Whether the signed in user may cancel the booking now. |
| canChangeDates | boolean | yes | Whether the signed in user may change the dates now. |

Example:

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study",
  "status": "requested",
  "cancellation": null,
  "decision": null,
  "loan": null,
  "routing": {
    "outcome": "routed",
    "purposeResult": "not_run",
    "reasons": [
      "high_value"
    ],
    "summary": null,
    "assessedAt": "2026-11-23T09:14:01+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00",
  "canCancel": true,
  "canChangeDates": true
}
```

## BookingItemInfo

Short description of a booked item.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the item. |
| inventoryNumber | string | yes | Inventory number printed on the item. |
| name | string | yes | Item name, for example the model. |
| categoryName | string | yes | Name of the category. |

Example:

```json
{
  "id": 46,
  "inventoryNumber": "EQ-CAM-003",
  "name": "Canon EOS R50",
  "categoryName": "Cameras"
}
```

## BookingSummary

Booking in the list of the signed in employee.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the booking. |
| item | [BookingItemInfo](models.md#bookingiteminfo) | yes | Booked item. |
| startDate | string (date) | yes | First day of the booking. |
| endDate | string (date) | yes | Last day of the booking (inclusive). |
| status | string | yes | requested, approved, declined, cancelled, issued, returned or overdue. Allowed values: `requested`, `approved`, `declined`, `cancelled`, `issued`, `returned`, `overdue`. |
| decision | [DecisionInfo](models.md#decisioninfo), nullable | yes | Current decision; null while the request waits for a decision. |
| createdAt | string (date-time) | yes | When the request was made (UTC). |

Example:

```json
{
  "id": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "status": "approved",
  "decision": {
    "source": "manager",
    "outcome": "approved",
    "decidedByName": "Daniel Hughes",
    "comment": null,
    "decidedAt": "2026-11-23T12:14:00+00:00"
  },
  "createdAt": "2026-11-23T09:14:00+00:00"
}
```

## CancellationInfo

Why a cancelled booking was cancelled, for example by the requester or because no decision was made in time.

| Property | Type | Required | Description |
|---|---|---|---|
| code | string | yes | by_requester, maintenance, request_expired or not_collected. Allowed values: `by_requester`, `maintenance`, `request_expired`, `not_collected`. |
| name | string | yes | Description of the reason. |

Example:

```json
{
  "code": "by_requester",
  "name": "Cancelled by the requester"
}
```

## CategoryResponse

Equipment category with its loan limit, usage guidelines and approval switches.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the category. |
| name | string | yes | Unique name. |
| description | string, nullable | yes | Optional description. |
| maxLoanDays | integer (int32) | yes | Longest loan in days that can be approved automatically. |
| usageGuidelines | string | yes | What items of the category may be used for; the AI assistant compares the purpose with it. |
| isSpecialised | boolean | yes | Requests for specialised items always go to a manager. |
| autoApprovalEnabled | boolean | yes | Switch for automatic approval in this category. |

Example:

```json
{
  "id": 3,
  "name": "Cameras",
  "description": "Photo and video cameras.",
  "maxLoanDays": 7,
  "usageGuidelines": "Recording interviews, events and product photos for work.",
  "isSpecialised": false,
  "autoApprovalEnabled": true
}
```

## CategorySummary

Category of an item as shown on the item card.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the category. |
| name | string | yes | Name of the category. |
| maxLoanDays | integer (int32) | yes | Longest loan in days that can be approved automatically. |
| usageGuidelines | string | yes | What items of the category may be used for. |
| isSpecialised | boolean | yes | Requests for specialised items always go to a manager. |

Example:

```json
{
  "id": 3,
  "name": "Cameras",
  "maxLoanDays": 7,
  "usageGuidelines": "Recording interviews, events and product photos for work.",
  "isSpecialised": false
}
```

## ChangeBookingDatesRequest

New dates of a requested or approved booking; the request is routed again.

| Property | Type | Required | Description |
|---|---|---|---|
| startDate | string (date) | yes | New first day; not in the past. |
| endDate | string (date) | yes | New last day (inclusive); not before the start date. |

Example:

```json
{
  "startDate": "2026-12-02",
  "endDate": "2026-12-04"
}
```

## CodeNameItem

Reference value with a stable code and a display name.

| Property | Type | Required | Description |
|---|---|---|---|
| code | string | yes | Stable code. |
| name | string | yes | Display name. |

Example:

```json
{
  "code": "good",
  "name": "Good"
}
```

## CreateBookingRequest

Request for an item for a date range.

| Property | Type | Required | Description |
|---|---|---|---|
| equipmentItemId | integer (int64) | yes | Identifier of the item to book. |
| startDate | string (date) | yes | First day; not in the past. |
| endDate | string (date) | yes | Last day (inclusive); not before the start date. |
| purpose | string | yes | What the item is needed for, 3 to 1000 characters; must not contain personal data. |

Example:

```json
{
  "equipmentItemId": 46,
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "purpose": "Recording a customer interview for the case study"
}
```

## CreateMaintenanceRequest

New maintenance record of an item.

| Property | Type | Required | Description |
|---|---|---|---|
| maintenanceTypeCode | string | yes | inspection, repair, calibration or cleaning. Allowed values: `inspection`, `repair`, `calibration`, `cleaning`. |
| startDate | string (date) | yes | First day of the maintenance. |
| endDate | string (date), nullable | yes | Last day (inclusive); null while the end is unknown; not before the start date. |
| takesOutOfService | boolean | yes | Whether the item cannot be booked during the maintenance. |
| description | string | yes | What is done, up to 2000 characters. |
| confirmCancellation | boolean | yes | Set to true after a 409 maintenance.confirmation_required to cancel the affected bookings. |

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

## CreateNamedItemRequest

New location, department or feature.

| Property | Type | Required | Description |
|---|---|---|---|
| name | string | yes | Unique name, up to 100 characters. |

Example:

```json
{
  "name": "Floor 4 equipment cabinet"
}
```

## CreateUserRequest

New user account.

| Property | Type | Required | Description |
|---|---|---|---|
| email | string | yes | Unique work e-mail address, up to 254 characters. |
| fullName | string | yes | Full name, up to 150 characters. |
| role | string | yes | employee, manager or administrator. Allowed values: `employee`, `manager`, `administrator`. |
| departmentId | integer (int64) | yes | Identifier of the department. |
| password | string | yes | Initial password, 12 to 128 characters with letters and digits. |

Example:

```json
{
  "email": "new.colleague@company.example",
  "fullName": "Alex Morgan",
  "role": "employee",
  "departmentId": 1,
  "password": "Initial-password-2026"
}
```

## CurrentUserResponse

Profile of the signed in user.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the user. |
| email | string | yes | Work e-mail address. |
| fullName | string | yes | Full name. |
| role | string | yes | employee, manager or administrator. Allowed values: `employee`, `manager`, `administrator`. |
| departmentId | integer (int64) | yes | Identifier of the department. |
| departmentName | string | yes | Name of the department. |
| privacyNoticeAcknowledged | boolean | yes | Whether the user has read the privacy notice. |

Example:

```json
{
  "id": 14,
  "email": "employee@company.example",
  "fullName": "Emma Clarke",
  "role": "employee",
  "departmentId": 1,
  "departmentName": "Engineering",
  "privacyNoticeAcknowledged": true
}
```

## DecideRequest

Decision of a manager on a routed request.

| Property | Type | Required | Description |
|---|---|---|---|
| outcome | string | yes | approved or declined. Allowed values: `approved`, `declined`. |
| comment | string, nullable | yes | Optional for an approval, required for a decline, up to 1000 characters. |

Example:

```json
{
  "outcome": "approved",
  "comment": "Approved for the customer interview."
}
```

## DecisionInfo

Who took the current decision: a manager (with name) or the AI assistant.

| Property | Type | Required | Description |
|---|---|---|---|
| source | string | yes | manager or ai_assistant. Allowed values: `manager`, `ai_assistant`. |
| outcome | string | yes | approved or declined; the assistant only approves. Allowed values: `approved`, `declined`. |
| decidedByName | string, nullable | yes | Full name of the manager; null for the assistant. |
| comment | string, nullable | yes | Comment of the manager. |
| decidedAt | string (date-time) | yes | When the decision was made (UTC). |

Example:

```json
{
  "source": "manager",
  "outcome": "approved",
  "decidedByName": "Daniel Hughes",
  "comment": null,
  "decidedAt": "2026-11-23T12:14:00+00:00"
}
```

## EquipmentDetails

Item card with category, location, features and effective status.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the item. |
| inventoryNumber | string | yes | Inventory number printed on the item. |
| name | string | yes | Item name, for example the model. |
| description | string, nullable | yes | Optional description. |
| category | [CategorySummary](models.md#categorysummary) | yes | Category with its loan limit and usage guidelines. |
| location | [NamedItem](models.md#nameditem) | yes | Where the item is kept. |
| value | number (double) | yes | Replacement value in EUR. |
| conditionCode | string | yes | new, good, fair or damaged. Allowed values: `new`, `good`, `fair`, `damaged`. |
| status | string | yes | Effective status: available, out_of_service or retired. Allowed values: `available`, `no_free_dates`, `out_of_service`, `retired`. |
| isSpecialised | boolean | yes | Item level flag; the item is also specialised when its category is. |
| features | array of [NamedItem](models.md#nameditem) | yes | Searchable features. |
| retiredAt | string (date-time), nullable | yes | When the item was retired; null while it is in use. |

Example:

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

## EquipmentHistoryEvent

Event in the history of an item (US-32).

| Property | Type | Required | Description |
|---|---|---|---|
| occurredAt | string (date-time) | yes | When the event happened (UTC). |
| kind | string | yes | issued, returned, maintenance or condition. Allowed values: `issued`, `returned`, `maintenance`, `condition`. |
| summary | string | yes | Description of the event. |
| bookingId | integer (int64), nullable | yes | Related booking, if any. |

Example:

```json
{
  "occurredAt": "2026-12-01T08:30:00+00:00",
  "kind": "issued",
  "summary": "Issued to Emma Clarke for 2026-12-01 to 2026-12-03",
  "bookingId": 1245
}
```

## EquipmentListItem

Item in the catalogue search result.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the item. |
| inventoryNumber | string | yes | Inventory number printed on the item. |
| name | string | yes | Item name, for example the model. |
| categoryId | integer (int64) | yes | Identifier of the category. |
| categoryName | string | yes | Name of the category. |
| locationId | integer (int64) | yes | Identifier of the location. |
| locationName | string | yes | Name of the location. |
| value | number (double) | yes | Replacement value in EUR. |
| conditionCode | string | yes | new, good, fair or damaged. Allowed values: `new`, `good`, `fair`, `damaged`. |
| status | string | yes | Effective status today: available, out_of_service or retired. Allowed values: `available`, `no_free_dates`, `out_of_service`, `retired`. |
| isSpecialised | boolean | yes | Whether the item or its category is specialised. |
| features | array of string | yes | Names of the features. |

Example:

```json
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
```

## LoanInfo

Issue and return of the item of a booking.

| Property | Type | Required | Description |
|---|---|---|---|
| issuedAt | string (date-time) | yes | When the item was handed out (UTC). |
| dueAt | string (date-time) | yes | When the item must be back (UTC): the end date at the organisation return time. |
| returnedAt | string (date-time), nullable | yes | When the item came back; null while it is on loan. |
| returnConditionCode | string, nullable | yes | Condition recorded at the return. Allowed values: `new`, `good`, `fair`, `damaged`, `null`. |
| returnComment | string, nullable | yes | Comment at the return; present for a damaged item. |

Example:

```json
{
  "issuedAt": "2026-12-01T08:30:00+00:00",
  "dueAt": "2026-12-03T16:00:00+00:00",
  "returnedAt": null,
  "returnConditionCode": null,
  "returnComment": null
}
```

## LoanListItem

Booking in the loan lists of administrators.

| Property | Type | Required | Description |
|---|---|---|---|
| bookingId | integer (int64) | yes | Identifier of the booking. |
| item | [BookingItemInfo](models.md#bookingiteminfo) | yes | Booked item. |
| requesterName | string, nullable | yes | Full name of the requester; null after anonymisation. |
| startDate | string (date) | yes | First day of the booking. |
| endDate | string (date) | yes | Last day of the booking (inclusive). |
| status | string | yes | approved, issued or overdue. Allowed values: `approved`, `issued`, `overdue`. |
| issuedAt | string (date-time), nullable | yes | When the item was issued; null when it is ready to issue. |
| dueAt | string (date-time), nullable | yes | When the item must be back; null when it is ready to issue. |

Example:

```json
{
  "bookingId": 1245,
  "item": {
    "id": 46,
    "inventoryNumber": "EQ-CAM-003",
    "name": "Canon EOS R50",
    "categoryName": "Cameras"
  },
  "requesterName": "Emma Clarke",
  "startDate": "2026-12-01",
  "endDate": "2026-12-03",
  "status": "issued",
  "issuedAt": "2026-12-01T08:30:00+00:00",
  "dueAt": "2026-12-03T16:00:00+00:00"
}
```

## MaintenanceRecordResponse

Maintenance record of an item.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the record. |
| maintenanceTypeCode | string | yes | inspection, repair, calibration or cleaning. Allowed values: `inspection`, `repair`, `calibration`, `cleaning`. |
| startDate | string (date) | yes | First day of the maintenance. |
| endDate | string (date), nullable | yes | Last day (inclusive); null while the end is unknown. |
| takesOutOfService | boolean | yes | Whether the item cannot be booked during the maintenance. |
| description | string | yes | What is done. |
| recordedByName | string | yes | Administrator who recorded it. |
| createdAt | string (date-time) | yes | When it was recorded (UTC). |

Example:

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

## NamedItem

Reference value with an identifier and a name.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier. |
| name | string | yes | Name. |

Example:

```json
{
  "id": 1,
  "name": "Main storage room"
}
```

## NotificationResponse

In-app notification of the signed in user.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the notification. |
| type | string | yes | request_approved, request_declined, return_reminder, loan_overdue, booking_cancelled_by_maintenance, request_expired or booking_not_collected. Allowed values: `request_approved`, `request_declined`, `return_reminder`, `loan_overdue`, `booking_cancelled_by_maintenance`, `request_expired`, `booking_not_collected`. |
| title | string | yes | Short title. |
| body | string | yes | Message text. |
| bookingId | integer (int64), nullable | yes | Related booking, if any. |
| createdAt | string (date-time) | yes | When the notification was created (UTC). |
| readAt | string (date-time), nullable | yes | When it was marked as read; null while unread. |

Example:

```json
{
  "id": 5120,
  "type": "request_approved",
  "title": "Request approved",
  "body": "Your request for Canon EOS R50 (2026-12-01 to 2026-12-03) was approved by Daniel Hughes.",
  "bookingId": 1245,
  "createdAt": "2026-11-23T12:14:00+00:00",
  "readAt": null
}
```

## PagedResultOfApprovalQueueItem

One page of a list with the total number of matching items.

| Property | Type | Required | Description |
|---|---|---|---|
| items | array of [ApprovalQueueItem](models.md#approvalqueueitem) | yes | Items of the requested page, in the order of the list. |
| page | integer (int32) | yes | Number of the returned page, starting at 1. |
| pageSize | integer (int32) | yes | Maximum number of items per page. |
| totalCount | integer (int32) | yes | Number of matching items on all pages. |
| totalPages | integer (int32) | no | Number of pages; 0 when nothing matches. |

Example:

```json
{
  "items": [
    {
      "bookingId": 1245,
      "item": {
        "id": 46,
        "inventoryNumber": "EQ-CAM-003",
        "name": "Canon EOS R50",
        "categoryName": "Cameras"
      },
      "itemValue": 799,
      "requesterId": 14,
      "requesterName": "Emma Clarke",
      "startDate": "2026-12-01",
      "endDate": "2026-12-03",
      "purpose": "Recording a customer interview for the case study",
      "reasons": [
        {
          "code": "high_value",
          "name": "The item is high value"
        }
      ],
      "summary": null,
      "requestedAt": "2026-11-23T09:14:00+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

## PagedResultOfAssessmentLogEntry

One page of a list with the total number of matching items.

| Property | Type | Required | Description |
|---|---|---|---|
| items | array of [AssessmentLogEntry](models.md#assessmentlogentry) | yes | Items of the requested page, in the order of the list. |
| page | integer (int32) | yes | Number of the returned page, starting at 1. |
| pageSize | integer (int32) | yes | Maximum number of items per page. |
| totalCount | integer (int32) | yes | Number of matching items on all pages. |
| totalPages | integer (int32) | no | Number of pages; 0 when nothing matches. |

Example:

```json
{
  "items": [
    {
      "id": 881,
      "bookingId": 1245,
      "itemName": "Canon EOS R50",
      "inventoryNumber": "EQ-CAM-003",
      "assessedAt": "2026-11-23T09:14:01+00:00",
      "checks": [
        {
          "code": "category_auto_approval",
          "name": "Automatic approval is switched on for the category",
          "passed": true,
          "observedValue": null,
          "limitValue": null
        },
        {
          "code": "max_duration",
          "name": "The loan does not exceed the maximum duration of the category",
          "passed": true,
          "observedValue": 3,
          "limitValue": 7
        },
        {
          "code": "not_specialised",
          "name": "Neither the item nor its category is specialised",
          "passed": true,
          "observedValue": null,
          "limitValue": null
        },
        {
          "code": "organisation_auto_approval",
          "name": "Automatic approval is switched on for the organisation",
          "passed": true,
          "observedValue": null,
          "limitValue": null
        },
        {
          "code": "value_threshold",
          "name": "The item value is below the low value threshold",
          "passed": false,
          "observedValue": 799,
          "limitValue": 500
        }
      ],
      "purposeResult": "not_run",
      "outcome": "routed",
      "reasons": [
        "high_value"
      ]
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

## PagedResultOfBookingSummary

One page of a list with the total number of matching items.

| Property | Type | Required | Description |
|---|---|---|---|
| items | array of [BookingSummary](models.md#bookingsummary) | yes | Items of the requested page, in the order of the list. |
| page | integer (int32) | yes | Number of the returned page, starting at 1. |
| pageSize | integer (int32) | yes | Maximum number of items per page. |
| totalCount | integer (int32) | yes | Number of matching items on all pages. |
| totalPages | integer (int32) | no | Number of pages; 0 when nothing matches. |

Example:

```json
{
  "items": [
    {
      "id": 1245,
      "item": {
        "id": 46,
        "inventoryNumber": "EQ-CAM-003",
        "name": "Canon EOS R50",
        "categoryName": "Cameras"
      },
      "startDate": "2026-12-01",
      "endDate": "2026-12-03",
      "status": "approved",
      "decision": {
        "source": "manager",
        "outcome": "approved",
        "decidedByName": "Daniel Hughes",
        "comment": null,
        "decidedAt": "2026-11-23T12:14:00+00:00"
      },
      "createdAt": "2026-11-23T09:14:00+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

## PagedResultOfEquipmentListItem

One page of a list with the total number of matching items.

| Property | Type | Required | Description |
|---|---|---|---|
| items | array of [EquipmentListItem](models.md#equipmentlistitem) | yes | Items of the requested page, in the order of the list. |
| page | integer (int32) | yes | Number of the returned page, starting at 1. |
| pageSize | integer (int32) | yes | Maximum number of items per page. |
| totalCount | integer (int32) | yes | Number of matching items on all pages. |
| totalPages | integer (int32) | no | Number of pages; 0 when nothing matches. |

Example:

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

## PagedResultOfLoanListItem

One page of a list with the total number of matching items.

| Property | Type | Required | Description |
|---|---|---|---|
| items | array of [LoanListItem](models.md#loanlistitem) | yes | Items of the requested page, in the order of the list. |
| page | integer (int32) | yes | Number of the returned page, starting at 1. |
| pageSize | integer (int32) | yes | Maximum number of items per page. |
| totalCount | integer (int32) | yes | Number of matching items on all pages. |
| totalPages | integer (int32) | no | Number of pages; 0 when nothing matches. |

Example:

```json
{
  "items": [
    {
      "bookingId": 1245,
      "item": {
        "id": 46,
        "inventoryNumber": "EQ-CAM-003",
        "name": "Canon EOS R50",
        "categoryName": "Cameras"
      },
      "requesterName": "Emma Clarke",
      "startDate": "2026-12-01",
      "endDate": "2026-12-03",
      "status": "issued",
      "issuedAt": "2026-12-01T08:30:00+00:00",
      "dueAt": "2026-12-03T16:00:00+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

## PagedResultOfNotificationResponse

One page of a list with the total number of matching items.

| Property | Type | Required | Description |
|---|---|---|---|
| items | array of [NotificationResponse](models.md#notificationresponse) | yes | Items of the requested page, in the order of the list. |
| page | integer (int32) | yes | Number of the returned page, starting at 1. |
| pageSize | integer (int32) | yes | Maximum number of items per page. |
| totalCount | integer (int32) | yes | Number of matching items on all pages. |
| totalPages | integer (int32) | no | Number of pages; 0 when nothing matches. |

Example:

```json
{
  "items": [
    {
      "id": 5120,
      "type": "request_approved",
      "title": "Request approved",
      "body": "Your request for Canon EOS R50 (2026-12-01 to 2026-12-03) was approved by Daniel Hughes.",
      "bookingId": 1245,
      "createdAt": "2026-11-23T12:14:00+00:00",
      "readAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

## PagedResultOfUserResponse

One page of a list with the total number of matching items.

| Property | Type | Required | Description |
|---|---|---|---|
| items | array of [UserResponse](models.md#userresponse) | yes | Items of the requested page, in the order of the list. |
| page | integer (int32) | yes | Number of the returned page, starting at 1. |
| pageSize | integer (int32) | yes | Maximum number of items per page. |
| totalCount | integer (int32) | yes | Number of matching items on all pages. |
| totalPages | integer (int32) | no | Number of pages; 0 when nothing matches. |

Example:

```json
{
  "items": [
    {
      "id": 14,
      "email": "employee@company.example",
      "fullName": "Emma Clarke",
      "role": "employee",
      "departmentId": 1,
      "departmentName": "Engineering",
      "isActive": true,
      "createdAt": "2026-05-12T08:00:00+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

## ProblemDetails

RFC 9457 problem details. "code" is a stable machine readable error code; "detail" is a message for people and may change. Validation errors list the messages per field in "errors"; booking and maintenance conflicts add details.

| Property | Type | Required | Description |
|---|---|---|---|
| type | string (uri) | no | Reference to the HTTP status definition. |
| title | string | yes | Short summary of the kind of error. |
| status | integer | yes | HTTP status code. |
| detail | string | no | Explanation of this occurrence for people; absent for errors raised by the framework. |
| instance | string | no | Path of the request. |
| code | string | yes | Stable error code; see docs/api/guides/errors.md. Allowed values: `access.forbidden`, `assistant.unavailable`, `auth.invalid_credentials`, `auth.invalid_refresh_token`, `auth.unauthorized`, `booking.decline_comment_required`, `booking.invalid_date_range`, `booking.invalid_purpose`, `booking.invalid_transition`, `booking.item_overdue`, `booking.item_still_on_loan`, `booking.item_under_maintenance`, `booking.overlap`, `booking.own_request`, `booking.start_date_in_past`, `booking.start_date_not_reached`, `category.invalid_max_loan_days`, `concurrency.conflict`, `equipment.duplicate_inventory_number`, `equipment.has_future_bookings`, `equipment.invalid_value`, `equipment.retired`, `loan.damage_comment_required`, `maintenance.confirmation_required`, `maintenance.invalid_period`, `reference.duplicate_name`, `request.rate_limited`, `resource.not_found`, `server.unexpected`, `settings.invalid_retention_period`, `settings.invalid_threshold`, `user.duplicate_email`, `user.self_change_not_allowed`, `validation.failed`. |
| traceId | string | yes | Correlation id of the request, also returned in the X-Correlation-ID header and written to the logs. |
| errors | map of array of string | no | Validation messages per field (camelCase), only for validation.failed. |
| conflictingPeriods | array of object | no | Booked periods that overlap the requested dates, only for booking.overlap. |
| affectedBookings | array of object | no | Bookings that the maintenance would cancel, only for maintenance.confirmation_required. |

## RequesterHistoryResponse

Return history of a requester shown to the manager (US-12); never sent to the language model.

| Property | Type | Required | Description |
|---|---|---|---|
| requesterId | integer (int64) | yes | Identifier of the requester. |
| requesterName | string | yes | Full name of the requester. |
| loanCount | integer (int32) | yes | Number of loans of the requester, anonymised loans excluded. |
| lateReturnCount | integer (int32) | yes | Number of loans returned after the due time. |
| lastLateReturnAt | string (date-time), nullable | yes | When the last late return happened; null if none. |

Example:

```json
{
  "requesterId": 14,
  "requesterName": "Emma Clarke",
  "loanCount": 12,
  "lateReturnCount": 1,
  "lastLateReturnAt": "2026-09-18T10:05:00+00:00"
}
```

## ReturnLoanRequest

Return of an issued item with its condition.

| Property | Type | Required | Description |
|---|---|---|---|
| conditionCode | string | yes | Condition at the return: new, good, fair or damaged. Allowed values: `new`, `good`, `fair`, `damaged`. |
| comment | string, nullable | yes | Required when the item is damaged, up to 1000 characters. |

Example:

```json
{
  "conditionCode": "damaged",
  "comment": "The lens cap is missing."
}
```

## RoutingInfo

Result of the latest run of the approval route for a booking.

| Property | Type | Required | Description |
|---|---|---|---|
| outcome | string | yes | pending, approved or routed. Allowed values: `pending`, `approved`, `routed`. |
| purposeResult | string | yes | pending, match, no_match, unavailable or not_run. Allowed values: `pending`, `match`, `no_match`, `unavailable`, `not_run`. |
| reasons | array of string | yes | Codes of the routing reasons. |
| summary | string, nullable | yes | Short summary prepared by the AI assistant; null while no assistant is connected. |
| assessedAt | string (date-time) | yes | When the approval route ran (UTC). |

Example:

```json
{
  "outcome": "routed",
  "purposeResult": "not_run",
  "reasons": [
    "high_value"
  ],
  "summary": null,
  "assessedAt": "2026-11-23T09:14:01+00:00"
}
```

## RoutingReasonInfo

Reason why a request was routed to the manager.

| Property | Type | Required | Description |
|---|---|---|---|
| code | string | yes | Code of the routing reason, for example high_value. Allowed values: `high_value`, `specialised`, `duration_exceeded`, `org_auto_approval_off`, `category_auto_approval_off`, `purpose_not_confirmed`, `assistant_unavailable`. |
| name | string | yes | Description of the reason. |

Example:

```json
{
  "code": "high_value",
  "name": "The item is high value"
}
```

## SaveCategoryRequest

New or changed category.

| Property | Type | Required | Description |
|---|---|---|---|
| name | string | yes | Unique name, up to 100 characters. |
| description | string, nullable | yes | Optional description, up to 500 characters. |
| maxLoanDays | integer (int32) | yes | Longest loan in days that can be approved automatically, 1 to 365. |
| usageGuidelines | string | yes | What items of the category may be used for, up to 2000 characters. |
| isSpecialised | boolean | yes | Requests for specialised items always go to a manager. |
| autoApprovalEnabled | boolean | yes | Switch for automatic approval in this category. |

Example:

```json
{
  "name": "Cameras",
  "description": "Photo and video cameras.",
  "maxLoanDays": 7,
  "usageGuidelines": "Recording interviews, events and product photos for work.",
  "isSpecialised": false,
  "autoApprovalEnabled": true
}
```

## SaveEquipmentRequest

New or changed item.

| Property | Type | Required | Description |
|---|---|---|---|
| inventoryNumber | string | yes | Unique inventory number, up to 30 letters, digits and hyphens. |
| name | string | yes | Item name, up to 150 characters. |
| description | string, nullable | yes | Optional description, up to 2000 characters. |
| categoryId | integer (int64) | yes | Identifier of the category. |
| locationId | integer (int64) | yes | Identifier of the location. |
| value | number (double) | yes | Replacement value in EUR, not negative, two decimals. |
| conditionCode | string | yes | new, good, fair or damaged. Allowed values: `new`, `good`, `fair`, `damaged`. |
| isSpecialised | boolean | yes | Marks the item as specialised even if its category is not. |
| featureIds | array of integer (int64), nullable | yes | Identifiers of up to 20 features. |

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

## SessionResponse

Access token for the Authorization header and the profile of the signed in user.

| Property | Type | Required | Description |
|---|---|---|---|
| accessToken | string | yes | JWT for the Authorization header; keep it in memory only. |
| accessTokenExpiresAt | string (date-time) | yes | When the access token expires (UTC), 15 minutes after it was issued. |
| user | [CurrentUserResponse](models.md#currentuserresponse) | yes | Profile of the signed in user. |

Example:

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

## SetPasswordRequest

New password of a user, set by an administrator.

| Property | Type | Required | Description |
|---|---|---|---|
| password | string | yes | New password, 12 to 128 characters with letters and digits. |

Example:

```json
{
  "password": "New-password-2026"
}
```

## SignInRequest

Credentials for signing in.

| Property | Type | Required | Description |
|---|---|---|---|
| email | string | yes | Work e-mail address, up to 254 characters. |
| password | string | yes | Password, up to 200 characters. |

Example:

```json
{
  "email": "employee@company.example",
  "password": "Your-password-123"
}
```

## UnreadCountResponse

Number of unread notifications.

| Property | Type | Required | Description |
|---|---|---|---|
| count | integer (int32) | yes | Number of unread notifications. |

Example:

```json
{
  "count": 2
}
```

## UpdateApprovalSettingsRequest

New organisation wide approval settings.

| Property | Type | Required | Description |
|---|---|---|---|
| lowValueThreshold | number (double) | yes | Low value threshold in EUR, above zero, two decimals. |
| autoApprovalEnabled | boolean | yes | Organisation wide switch for automatic approval. |
| retentionDays | integer (int32) | yes | Retention period of personal data of loans, 30 to 3650 days. |
| returnTime | string | yes | Local return time on the end date (HH:mm:ss). |

Example:

```json
{
  "lowValueThreshold": 500,
  "autoApprovalEnabled": true,
  "retentionDays": 365,
  "returnTime": "18:00:00"
}
```

## UpdateUserRequest

Changed user account.

| Property | Type | Required | Description |
|---|---|---|---|
| fullName | string | yes | Full name, up to 150 characters. |
| role | string | yes | employee, manager or administrator; a role change ends the sessions of the user. Allowed values: `employee`, `manager`, `administrator`. |
| departmentId | integer (int64) | yes | Identifier of the department. |
| isActive | boolean | yes | Inactive users cannot sign in. |

Example:

```json
{
  "fullName": "Emma Clarke",
  "role": "manager",
  "departmentId": 1,
  "isActive": true
}
```

## UserResponse

User account as administrators see it.

| Property | Type | Required | Description |
|---|---|---|---|
| id | integer (int64) | yes | Identifier of the user. |
| email | string | yes | Work e-mail address. |
| fullName | string | yes | Full name. |
| role | string | yes | employee, manager or administrator. Allowed values: `employee`, `manager`, `administrator`. |
| departmentId | integer (int64) | yes | Identifier of the department. |
| departmentName | string | yes | Name of the department. |
| isActive | boolean | yes | Whether the user can sign in. |
| createdAt | string (date-time) | yes | When the account was created (UTC). |

Example:

```json
{
  "id": 14,
  "email": "employee@company.example",
  "fullName": "Emma Clarke",
  "role": "employee",
  "departmentId": 1,
  "departmentName": "Engineering",
  "isActive": true,
  "createdAt": "2026-05-12T08:00:00+00:00"
}
```
