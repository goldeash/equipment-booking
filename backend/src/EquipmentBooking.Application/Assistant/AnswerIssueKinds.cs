namespace EquipmentBooking.Application.Assistant;

/// <summary>Kinds of problems that the server finds in a drafted answer.</summary>
public static class AnswerIssueKinds
{
    public const string UnknownItem = "unknown_item";
    public const string WrongName = "wrong_name";
    public const string NotLookedUp = "not_looked_up";
    public const string NotFree = "not_free";
    public const string WrongLanguage = "wrong_language";
    public const string WrongRule = "wrong_rule";
    public const string PersonalData = "personal_data";
    public const string WrongDates = "wrong_dates";
    public const string NotRechecked = "not_rechecked";
    public const string MissedFreeItems = "missed_free_items";
    public const string RangeNotSearched = "range_not_searched";
    public const string WrongLoanLimit = "wrong_loan_limit";
}
