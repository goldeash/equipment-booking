using System.Reflection;
using EquipmentBooking.Application.Assistant;
using EquipmentBooking.Application.Catalogue;
using EquipmentBooking.Application.Loans;
using EquipmentBooking.Domain.Approval;
using EquipmentBooking.Domain.Bookings;
using EquipmentBooking.Domain.Catalogue;
using EquipmentBooking.Domain.Maintenance;
using EquipmentBooking.Domain.Notifications;
using EquipmentBooking.Domain.Users;

namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>
/// Fixed sets of values of string properties and query parameters, taken from the code constants, so the
/// enumerations of the specification always match the values the API accepts and returns.
/// </summary>
internal static class AllowedValues
{
    private static readonly IReadOnlyList<string> BookingStatuses = BookingStatusCodes.All;
    private static readonly IReadOnlyList<string> Conditions = ItemConditionCodes.All;
    private static readonly IReadOnlyList<string> Roles = RoleCodes.All;
    private static readonly IReadOnlyList<string> ItemStatuses = [ItemStatusCodes.Available, ItemStatusCodes.NoFreeDates, ItemStatusCodes.OutOfService, ItemStatusCodes.Retired];
    private static readonly IReadOnlyList<string> MaintenanceTypes = Constants(typeof(MaintenanceTypeCodes));
    private static readonly IReadOnlyList<string> Decisions = [DecisionOutcomes.Approved, DecisionOutcomes.Declined];
    private static readonly IReadOnlyList<string> AssessmentResults = Constants(typeof(AssessmentOutcomes));
    private static readonly IReadOnlyList<string> PurposeCheckResults = Constants(typeof(PurposeResults));
    private static readonly IReadOnlyList<string> Reasons = Constants(typeof(RoutingReasonCodes));

    /// <summary>Values per model property, keyed by "Model.jsonProperty".</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Properties = new Dictionary<string, IReadOnlyList<string>>
    {
        ["BookingDetails.status"] = BookingStatuses,
        ["BookingSummary.status"] = BookingStatuses,
        ["LoanListItem.status"] = [BookingStatusCodes.Approved, BookingStatusCodes.Issued, BookingStatusCodes.Overdue],
        ["EquipmentListItem.status"] = ItemStatuses,
        ["EquipmentDetails.status"] = ItemStatuses,
        ["EquipmentListItem.conditionCode"] = Conditions,
        ["EquipmentDetails.conditionCode"] = Conditions,
        ["SaveEquipmentRequest.conditionCode"] = Conditions,
        ["ReturnLoanRequest.conditionCode"] = Conditions,
        ["LoanInfo.returnConditionCode"] = Conditions,
        ["CurrentUserResponse.role"] = Roles,
        ["UserResponse.role"] = Roles,
        ["CreateUserRequest.role"] = Roles,
        ["UpdateUserRequest.role"] = Roles,
        ["CreateMaintenanceRequest.maintenanceTypeCode"] = MaintenanceTypes,
        ["MaintenanceRecordResponse.maintenanceTypeCode"] = MaintenanceTypes,
        ["AssistantReply.outcome"] = [AssistantOutcomes.Answered, AssistantOutcomes.Refused],
        ["AssistantMessage.role"] = [AssistantRoles.User, AssistantRoles.Assistant],
        ["BookedPeriod.kind"] = [BookedPeriod.BookingKind, BookedPeriod.MaintenanceKind, BookedPeriod.OverdueKind],
        ["EquipmentHistoryEvent.kind"] = ["issued", "returned", "maintenance", "condition"],
        ["DecisionInfo.source"] = [DecisionSourceCodes.Manager, DecisionSourceCodes.AiAssistant],
        ["DecisionInfo.outcome"] = Decisions,
        ["DecideRequest.outcome"] = Decisions,
        ["RoutingInfo.outcome"] = AssessmentResults,
        ["AssessmentLogEntry.outcome"] = AssessmentResults,
        ["RoutingInfo.purposeResult"] = PurposeCheckResults,
        ["AssessmentLogEntry.purposeResult"] = PurposeCheckResults,
        ["RoutingInfo.reasons"] = Reasons,
        ["AssessmentLogEntry.reasons"] = Reasons,
        ["RoutingReasonInfo.code"] = Reasons,
        ["CancellationInfo.code"] = Constants(typeof(CancellationReasonCodes)),
        ["AssessmentCheckInfo.code"] = ApprovalCheckTypeCodes.All,
        ["NotificationResponse.type"] = Constants(typeof(NotificationTypeCodes)),
    };

    /// <summary>Values per query parameter, keyed by "METHOD /path parameter".</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> QueryParameters = new Dictionary<string, IReadOnlyList<string>>
    {
        ["GET /api/v1/equipment sort"] = EquipmentListQueryValidator.SortFields,
        ["GET /api/v1/me/bookings status"] = BookingStatuses,
        ["GET /api/v1/loans state"] = LoanStates.All,
        ["GET /api/v1/users role"] = Roles,
        ["GET /api/v1/approval-assessments outcome"] = AssessmentResults,
    };

    private static IReadOnlyList<string> Constants(Type type) =>
        [.. type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)];
}
