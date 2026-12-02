using EquipmentBooking.Application.Common.Errors;
using EquipmentBooking.Domain.Common;

namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>
/// Errors of every operation with the exact codes and messages of the API. Errors that every operation of a
/// kind can return (401 without a session, 403 for a missing role, 429 and 500) are added by
/// <see cref="ApiDocumentTransformer"/>; this catalogue lists the errors specific to an operation.
/// </summary>
internal static class ErrorCatalogue
{
    public static readonly DocumentedError Unauthorized = new(401, ErrorCodes.Unauthorized, "Unauthorized", null);
    public static readonly DocumentedError Forbidden = new(403, ErrorCodes.Forbidden, "Forbidden", null);
    public static readonly DocumentedError RateLimited = new(429, ErrorCodes.RateLimited, "Too many requests", "The request limit was exceeded. Wait a minute and try again.");
    public static readonly DocumentedError Unexpected = new(500, ErrorCodes.Unexpected, "Unexpected error", "An unexpected error occurred.");

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<DocumentedError>> Errors = new Dictionary<string, IReadOnlyList<DocumentedError>>
    {
        ["POST /api/v1/auth/sessions"] =
        [
            Invalid("email", "'Email' is not a valid email address."),
            new(401, ErrorCodes.InvalidCredentials, "Authentication failed", "The e-mail address or password is incorrect."),
        ],
        ["POST /api/v1/auth/sessions/refresh"] =
        [
            new(401, ErrorCodes.InvalidRefreshToken, "Authentication failed", "The session has expired. Please sign in again."),
        ],
        ["GET /api/v1/me/bookings"] = [Invalid("status", "'Status' must be one of: requested, approved, declined, cancelled, issued, returned, overdue.")],
        ["PUT /api/v1/me/notifications/{id}/read-state"] = [NotFound("Notification", 5120)],

        ["POST /api/v1/assistant/replies"] =
        [
            Invalid("messages[0].content", "The message must not be empty."),
            new(503, ErrorCodes.AssistantUnavailable, "Service unavailable", "The assistant is temporarily unavailable. Please try again in a minute or use the catalogue search."),
        ],

        ["GET /api/v1/equipment"] = [Invalid("availableTo", "Both 'availableFrom' and 'availableTo' must be given.")],
        ["GET /api/v1/equipment/{id}"] = [NotFound("Equipment item", 46)],
        ["GET /api/v1/equipment/{id}/booked-periods"] = [Invalid("to", "The range must not exceed 366 days."), NotFound("Equipment item", 46)],
        ["GET /api/v1/equipment/{id}/history"] = [NotFound("Equipment item", 46)],
        ["POST /api/v1/equipment"] =
        [
            Invalid("conditionCode", "'Condition Code' must be one of: new, good, fair, damaged."),
            new(409, ErrorCodes.DuplicateInventoryNumber, "Conflict", "An item with this inventory number already exists."),
        ],
        ["PUT /api/v1/equipment/{id}"] =
        [
            Invalid("conditionCode", "'Condition Code' must be one of: new, good, fair, damaged."),
            NotFound("Equipment item", 46),
            new(409, ErrorCodes.DuplicateInventoryNumber, "Conflict", "An item with this inventory number already exists."),
            Concurrency(),
            Rule(DomainErrorCodes.ItemRetired, "The item is retired and can no longer be changed or booked."),
        ],
        ["POST /api/v1/equipment/{id}/retirement"] =
        [
            NotFound("Equipment item", 46),
            Rule(ErrorCodes.ItemHasFutureBookings, "The item has current or future bookings or an overdue loan. Cancel or complete them before retiring the item."),
            Rule(DomainErrorCodes.ItemRetired, "The item is retired and can no longer be changed or booked."),
        ],
        ["GET /api/v1/equipment/{itemId}/maintenance-records"] = [NotFound("Equipment item", 46)],
        ["POST /api/v1/equipment/{itemId}/maintenance-records"] =
        [
            Invalid("maintenanceTypeCode", "The maintenance type does not exist."),
            NotFound("Equipment item", 46),
            new(
                409,
                ErrorCodes.ConfirmationRequired,
                "Conflict",
                "Bookings exist in the maintenance period. Confirm to cancel them and notify the employees.",
                new Dictionary<string, object?>
                {
                    ["affectedBookings"] = new[] { new { bookingId = 1245, startDate = "2026-12-01", endDate = "2026-12-03", status = "approved", requesterName = "Emma Clarke" } },
                }),
            new(409, ErrorCodes.ItemUnderMaintenance, "Conflict", "The item is out of service for maintenance on some of the selected dates."),
            Rule(DomainErrorCodes.InvalidMaintenancePeriod, "The item is on loan in this period. Record the return first or choose later dates."),
        ],

        ["POST /api/v1/bookings"] =
        [
            Invalid("endDate", "The end date must not be before the start date."),
            NotFound("Equipment item", 46),
            Overlap(),
            new(409, ErrorCodes.ItemUnderMaintenance, "Conflict", "The item is out of service for maintenance on some of the selected dates."),
            Rule(DomainErrorCodes.StartDateInPast, "The start date must not be in the past."),
            Rule(ErrorCodes.ItemOverdue, "The item has not been returned from an overdue loan yet, so it cannot be booked."),
            Rule(DomainErrorCodes.ItemRetired, "The item is retired and can no longer be changed or booked."),
            Rule(DomainErrorCodes.InvalidPurpose, "The purpose must contain 3 to 1000 characters."),
        ],
        ["GET /api/v1/bookings/{id}"] = [NotFound("Booking", 1245)],
        ["PATCH /api/v1/bookings/{id}"] =
        [
            Invalid("endDate", "The end date must not be before the start date."),
            NotFound("Booking", 1245),
            Overlap(),
            new(409, ErrorCodes.ItemUnderMaintenance, "Conflict", "The item is out of service for maintenance on some of the selected dates."),
            Concurrency(),
            TransitionConflict(),
            Rule(DomainErrorCodes.InvalidTransition, "A booking with the status 'issued' cannot change to 'requested'."),
            Rule(DomainErrorCodes.StartDateInPast, "The start date must not be in the past."),
            Rule(ErrorCodes.ItemOverdue, "The item has not been returned from an overdue loan yet, so it cannot be booked."),
        ],
        ["POST /api/v1/bookings/{id}/cancellation"] =
        [
            NotFound("Booking", 1245),
            Concurrency(),
            TransitionConflict(),
            Rule(DomainErrorCodes.InvalidTransition, "A booking with the status 'issued' cannot change to 'cancelled'."),
        ],
        ["POST /api/v1/bookings/{id}/decisions"] =
        [
            Invalid("comment", "A comment is required to decline a request."),
            new(404, ErrorCodes.NotFound, "Resource not found", "Routed request '1245' was not found."),
            Concurrency(),
            TransitionConflict(),
            Rule(DomainErrorCodes.OwnRequest, "A manager cannot decide on an own request."),
            Rule(DomainErrorCodes.InvalidTransition, "A booking with the status 'approved' cannot change to 'approved'."),
        ],
        ["GET /api/v1/bookings/{id}/requester-history"] = [NotFound("Booking", 1245)],
        ["POST /api/v1/bookings/{id}/loan"] =
        [
            NotFound("Booking", 1245),
            Concurrency(),
            TransitionConflict(),
            Rule(DomainErrorCodes.StartDateNotReached, "The item can be issued from the start date of the booking."),
            Rule(ErrorCodes.ItemStillOnLoan, "The item has not been returned from the previous loan yet."),
            Rule(DomainErrorCodes.InvalidTransition, "A booking with the status 'requested' cannot change to 'issued'."),
        ],
        ["PUT /api/v1/bookings/{id}/loan/return"] =
        [
            Invalid("comment", "A comment describing the damage is required."),
            NotFound("Booking", 1245),
            Concurrency(),
            TransitionConflict(),
            Rule(DomainErrorCodes.InvalidTransition, "A booking with the status 'approved' cannot change to 'returned'."),
        ],

        ["GET /api/v1/approval-assessments"] = [Invalid("outcome", "'Outcome' must be pending, approved or routed.")],
        ["GET /api/v1/loans"] = [Invalid("state", "'State' must be one of: ready, active, overdue.")],

        ["POST /api/v1/categories"] =
        [
            Invalid("maxLoanDays", "'Max Loan Days' must be between 1 and 365. You entered 0."),
            DuplicateName(),
        ],
        ["PUT /api/v1/categories/{id}"] =
        [
            Invalid("maxLoanDays", "'Max Loan Days' must be between 1 and 365. You entered 0."),
            NotFound("Category", 3),
            DuplicateName(),
        ],
        ["POST /api/v1/locations"] = [Invalid("name", "'Name' must not be empty."), DuplicateName()],
        ["POST /api/v1/departments"] = [Invalid("name", "'Name' must not be empty."), DuplicateName()],
        ["POST /api/v1/features"] = [Invalid("name", "'Name' must not be empty."), DuplicateName()],

        ["PUT /api/v1/settings/approval"] = [Invalid("retentionDays", "'Retention Days' must be between 30 and 3650. You entered 10.")],

        ["GET /api/v1/users"] = [Invalid("role", "'Role' must be one of: employee, manager, administrator.")],
        ["POST /api/v1/users"] =
        [
            Invalid("password", "The password must contain letters and digits."),
            new(409, ErrorCodes.DuplicateEmail, "Conflict", "A user with this e-mail address already exists."),
        ],
        ["PUT /api/v1/users/{id}"] =
        [
            Invalid("departmentId", "The department does not exist."),
            NotFound("User", 14),
            Rule(ErrorCodes.SelfChangeNotAllowed, "Administrators cannot deactivate themselves or remove their own administrator role."),
        ],
        ["PUT /api/v1/users/{id}/password"] =
        [
            Invalid("password", "The password must contain letters and digits."),
            NotFound("User", 14),
        ],
    };

    /// <summary>All operation keys of the catalogue, used to check that it matches the document.</summary>
    public static IEnumerable<string> Keys => Errors.Keys;

    public static IReadOnlyList<DocumentedError> For(string operationKey) =>
        Errors.TryGetValue(operationKey, out var errors) ? errors : [];

    private static DocumentedError Invalid(string field, string message) =>
        new(400, ErrorCodes.ValidationFailed, "Validation failed", "One or more fields are invalid.", new Dictionary<string, object?>
        {
            ["errors"] = new Dictionary<string, string[]> { [field] = [message] },
        });

    private static DocumentedError NotFound(string resource, long id) =>
        new(404, ErrorCodes.NotFound, "Resource not found", $"{resource} '{id}' was not found.");

    /// <summary>A status change that the database rejects because a concurrent request changed the booking first.</summary>
    private static DocumentedError TransitionConflict() =>
        new(409, DomainErrorCodes.InvalidTransition, "Conflict", "The status change is not allowed.");

    private static DocumentedError Rule(string code, string message) =>
        new(422, code, "Business rule violated", message);

    private static DocumentedError Concurrency() =>
        new(409, ErrorCodes.ConcurrencyConflict, "Concurrent update", "The resource was changed by another request. Reload it and try again.");

    private static DocumentedError DuplicateName() =>
        new(409, ErrorCodes.DuplicateName, "Conflict", "A record with the same unique value already exists.");

    private static DocumentedError Overlap() =>
        new(409, ErrorCodes.BookingOverlap, "Conflict", "The item is already booked for some of the selected dates.", new Dictionary<string, object?>
        {
            ["conflictingPeriods"] = new[] { new { startDate = "2026-12-02", endDate = "2026-12-04" } },
        });
}
