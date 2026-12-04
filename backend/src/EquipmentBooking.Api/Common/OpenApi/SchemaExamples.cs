using EquipmentBooking.Application.Approval;
using EquipmentBooking.Application.Assistant;
using EquipmentBooking.Application.Auth;
using EquipmentBooking.Application.Bookings;
using EquipmentBooking.Application.Catalogue;
using EquipmentBooking.Application.Loans;
using EquipmentBooking.Application.Maintenance;
using EquipmentBooking.Application.Notifications;
using EquipmentBooking.Application.Settings;
using EquipmentBooking.Application.Users;

namespace EquipmentBooking.Api.Common.OpenApi;

/// <summary>
/// Example instance of every request and response model. The examples are real C# objects, so they always
/// have the shape of the API models; they describe one consistent scenario: Emma Clarke from Engineering
/// books a camera, her manager Daniel Hughes approves it and the administrator Laura Bennett issues it.
/// </summary>
internal static class SchemaExamples
{
    private static readonly DateTimeOffset RequestedAt = new(2026, 11, 23, 9, 14, 0, TimeSpan.Zero);
    private static readonly DateOnly StartDate = new(2026, 12, 1);
    private static readonly DateOnly EndDate = new(2026, 12, 3);
    private static readonly DateTimeOffset IssuedAt = new(2026, 12, 1, 8, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset DueAt = new(2026, 12, 3, 16, 0, 0, TimeSpan.Zero);

    private static readonly BookingItemInfo Camera = new(46, "EQ-CAM-003", "Canon EOS R50", "Cameras");

    private static readonly CurrentUserResponse Employee = new(14, "employee@company.example", "Emma Clarke", "employee", 1, "Engineering", true);

    private static readonly DecisionInfo Approval = new("manager", "approved", "Daniel Hughes", null, RequestedAt.AddHours(3));

    private static readonly RoutingInfo Routing = new("routed", "not_run", ["high_value"], null, RequestedAt.AddSeconds(1));

    private static readonly LoanInfo OpenLoan = new(IssuedAt, DueAt, null, null, null);

    private static readonly BookingDetails RequestedBooking = new(
        1245,
        Camera,
        14,
        "Emma Clarke",
        StartDate,
        EndDate,
        "Recording a customer interview for the case study",
        "requested",
        null,
        null,
        null,
        Routing,
        RequestedAt,
        CanCancel: true,
        CanChangeDates: true);

    /// <summary>Responses of operations that change the status of a booking, each showing the resulting state. CanCancel and CanChangeDates are
    /// true only for the requester, so they are false in the responses to managers and administrators.</summary>
    private static readonly IReadOnlyDictionary<string, (string Name, object Value)> OperationExamples = new Dictionary<string, (string Name, object Value)>
    {
        ["POST /api/v1/bookings"] = ("routed request", RequestedBooking),
        ["POST /api/v1/bookings/{id}/decisions"] = ("approved", RequestedBooking with { Status = "approved", Decision = Approval, CanCancel = false, CanChangeDates = false }),
        ["POST /api/v1/bookings/{id}/loan"] = ("issued", RequestedBooking with { Status = "issued", Decision = Approval, Loan = OpenLoan, CanCancel = false, CanChangeDates = false }),
        ["PUT /api/v1/bookings/{id}/loan/return"] = ("returned", RequestedBooking with
        {
            Status = "returned",
            Decision = Approval,
            Loan = OpenLoan with { ReturnedAt = DueAt.AddHours(-2), ReturnConditionCode = "damaged", ReturnComment = "The lens cap is missing." },
            CanCancel = false,
            CanChangeDates = false,
        }),
        ["POST /api/v1/bookings/{id}/cancellation"] = ("cancelled", RequestedBooking with
        {
            Status = "cancelled",
            Cancellation = new CancellationInfo("by_requester", "Cancelled by the requester"),
            CanCancel = false,
            CanChangeDates = false,
        }),
    };

    private static readonly IReadOnlyDictionary<Type, object> Examples = new Dictionary<Type, object>
    {
        [typeof(SignInRequest)] = new SignInRequest("employee@company.example", "Your-password-123"),
        [typeof(SessionResponse)] = new SessionResponse("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxNCJ9.signature", RequestedAt.AddMinutes(15), Employee),
        [typeof(CurrentUserResponse)] = Employee,
        [typeof(EquipmentListItem)] = new EquipmentListItem(46, "EQ-CAM-003", "Canon EOS R50", 3, "Cameras", 1, "Main storage room", 799.00m, "good", "available", false, ["4K", "Wireless", "Zoom lens"]),
        [typeof(EquipmentDetails)] = new EquipmentDetails(
            46,
            "EQ-CAM-003",
            "Canon EOS R50",
            "Canon EOS R50 from the cameras pool. 4K, Zoom lens, Wireless.",
            new CategorySummary(3, "Cameras", 7, "Recording interviews, events and product photos for work.", false),
            new NamedItem(1, "Main storage room"),
            799.00m,
            "good",
            "available",
            false,
            [new NamedItem(1, "4K"), new NamedItem(6, "Wireless"), new NamedItem(12, "Zoom lens")],
            null),
        [typeof(CategorySummary)] = new CategorySummary(3, "Cameras", 7, "Recording interviews, events and product photos for work.", false),
        [typeof(NamedItem)] = new NamedItem(1, "Main storage room"),
        [typeof(CodeNameItem)] = new CodeNameItem("good", "Good"),
        [typeof(BookedPeriod)] = new BookedPeriod(StartDate, EndDate, BookedPeriod.BookingKind),
        [typeof(EquipmentHistoryEvent)] = new EquipmentHistoryEvent(IssuedAt, "issued", "Issued to Emma Clarke for 2026-12-01 to 2026-12-03", 1245),
        [typeof(SaveEquipmentRequest)] = new SaveEquipmentRequest("EQ-CAM-021", "Canon EOS R50", "Mirrorless camera for interviews and events.", 3, 1, 799.00m, "new", false, [1, 6, 12]),
        [typeof(CategoryResponse)] = new CategoryResponse(3, "Cameras", "Photo and video cameras.", 7, "Recording interviews, events and product photos for work.", false, true),
        [typeof(SaveCategoryRequest)] = new SaveCategoryRequest("Cameras", "Photo and video cameras.", 7, "Recording interviews, events and product photos for work.", false, true),
        [typeof(CreateNamedItemRequest)] = new CreateNamedItemRequest("Floor 4 equipment cabinet"),
        [typeof(CreateBookingRequest)] = new CreateBookingRequest(46, StartDate, EndDate, "Recording a customer interview for the case study"),
        [typeof(ChangeBookingDatesRequest)] = new ChangeBookingDatesRequest(StartDate.AddDays(1), EndDate.AddDays(1)),
        [typeof(BookingItemInfo)] = Camera,
        [typeof(BookingDetails)] = RequestedBooking,
        [typeof(BookingSummary)] = new BookingSummary(1245, Camera, StartDate, EndDate, "approved", Approval, RequestedAt),
        [typeof(DecisionInfo)] = Approval,
        [typeof(LoanInfo)] = OpenLoan,
        [typeof(RoutingInfo)] = Routing,
        [typeof(CancellationInfo)] = new CancellationInfo("by_requester", "Cancelled by the requester"),
        [typeof(DecideRequest)] = new DecideRequest("approved", "Approved for the customer interview."),
        [typeof(ApprovalQueueItem)] = new ApprovalQueueItem(
            1245,
            Camera,
            799.00m,
            14,
            "Emma Clarke",
            StartDate,
            EndDate,
            "Recording a customer interview for the case study",
            [new RoutingReasonInfo("high_value", "The item is high value")],
            null,
            RequestedAt),
        [typeof(RoutingReasonInfo)] = new RoutingReasonInfo("high_value", "The item is high value"),
        [typeof(RequesterHistoryResponse)] = new RequesterHistoryResponse(14, "Emma Clarke", 12, 1, new DateTimeOffset(2026, 9, 18, 10, 5, 0, TimeSpan.Zero)),
        [typeof(AssessmentLogEntry)] = new AssessmentLogEntry(
            881,
            1245,
            "Canon EOS R50",
            "EQ-CAM-003",
            RequestedAt.AddSeconds(1),
            [
                new AssessmentCheckInfo("category_auto_approval", "Automatic approval is switched on for the category", true, null, null),
                new AssessmentCheckInfo("max_duration", "The loan does not exceed the maximum duration of the category", true, 3.00m, 7.00m),
                new AssessmentCheckInfo("not_specialised", "Neither the item nor its category is specialised", true, null, null),
                new AssessmentCheckInfo("organisation_auto_approval", "Automatic approval is switched on for the organisation", true, null, null),
                new AssessmentCheckInfo("value_threshold", "The item value is below the low value threshold", false, 799.00m, 500.00m),
            ],
            "not_run",
            "routed",
            ["high_value"]),
        [typeof(AssessmentCheckInfo)] = new AssessmentCheckInfo("value_threshold", "The item value is below the low value threshold", false, 799.00m, 500.00m),
        [typeof(LoanListItem)] = new LoanListItem(1245, Camera, "Emma Clarke", StartDate, EndDate, "issued", IssuedAt, DueAt),
        [typeof(ReturnLoanRequest)] = new ReturnLoanRequest("damaged", "The lens cap is missing."),
        [typeof(MaintenanceRecordResponse)] = new MaintenanceRecordResponse(301, "repair", new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 8), true, "Replace the lens cap and check the sensor.", "Laura Bennett", RequestedAt.AddDays(11)),
        [typeof(CreateMaintenanceRequest)] = new CreateMaintenanceRequest("repair", new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 8), true, "Replace the lens cap and check the sensor.", false),
        [typeof(NotificationResponse)] = new NotificationResponse(5120, "request_approved", "Request approved", "Your request for Canon EOS R50 (2026-12-01 to 2026-12-03) was approved by Daniel Hughes.", 1245, RequestedAt.AddHours(3), null),
        [typeof(UnreadCountResponse)] = new UnreadCountResponse(2),
        [typeof(ApprovalSettingsResponse)] = new ApprovalSettingsResponse(500.00m, true, 365, new TimeOnly(18, 0), "Europe/Vilnius"),
        [typeof(UpdateApprovalSettingsRequest)] = new UpdateApprovalSettingsRequest(500.00m, true, 365, new TimeOnly(18, 0)),
        [typeof(UserResponse)] = new UserResponse(14, "employee@company.example", "Emma Clarke", "employee", 1, "Engineering", true, new DateTimeOffset(2026, 5, 12, 8, 0, 0, TimeSpan.Zero)),
        [typeof(CreateUserRequest)] = new CreateUserRequest("new.colleague@company.example", "Alex Morgan", "employee", 1, "Initial-password-2026"),
        [typeof(UpdateUserRequest)] = new UpdateUserRequest("Emma Clarke", "manager", 1, true),
        [typeof(SetPasswordRequest)] = new SetPasswordRequest("New-password-2026"),
        [typeof(AssistantRequest)] = new AssistantRequest([new AssistantMessage("user", "I need a camera for a customer interview from 1 to 3 December")]),
        [typeof(AssistantMessage)] = new AssistantMessage("user", "I need a camera for a customer interview from 1 to 3 December"),
        [typeof(AssistantReply)] = new AssistantReply(
            "These cameras are free from 1 to 3 December:\n\n- **Canon EOS R50** (EQ-CAM-003): 4K video and a wireless microphone input, good for interviews.\n\nOpen the item to send a request; cameras can be borrowed for up to 7 days.",
            "answered",
            [new AssistantItemReference(46, "EQ-CAM-003", "Canon EOS R50", "Cameras")],
            ["search_catalogue", "get_item_details"],
            "openai/gpt-oss-120b",
            false,
            StartDate,
            EndDate),
        [typeof(AssistantItemReference)] = new AssistantItemReference(46, "EQ-CAM-003", "Canon EOS R50", "Cameras"),
        [typeof(AssistantMetricsResponse)] = new AssistantMetricsResponse(
            RequestedAt,
            42,
            38,
            3,
            1,
            2,
            4,
            0,
            1840,
            6210,
            61200,
            9300,
            new Dictionary<string, long> { ["search_catalogue"] = 35, ["get_item_details"] = 14, ["get_booked_periods"] = 9, ["list_categories"] = 4, ["list_locations_and_features"] = 1 },
            new Dictionary<string, long> { ["match"] = 12, ["no_match"] = 5, ["unavailable"] = 1 }),
    };

    public static bool TryGet(Type type, out object example) => Examples.TryGetValue(type, out example!);

    public static bool TryGetForOperation(string operationKey, out (string Name, object Value) example) =>
        OperationExamples.TryGetValue(operationKey, out example);
}
