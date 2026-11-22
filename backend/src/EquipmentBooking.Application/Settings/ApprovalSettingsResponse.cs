namespace EquipmentBooking.Application.Settings;

/// <summary>Organisation wide approval settings.</summary>
/// <param name="LowValueThreshold">Items with a value equal to or above it are high value and always go to a manager (EUR).</param>
/// <param name="AutoApprovalEnabled">Organisation wide switch for automatic approval.</param>
/// <param name="RetentionDays">Days after the return after which the personal data of a loan are anonymised.</param>
/// <param name="ReturnTime">Local time on the end date by which items must be returned (HH:mm:ss).</param>
/// <param name="TimeZone">IANA time zone of the organisation, for example Europe/Vilnius.</param>
public sealed record ApprovalSettingsResponse(
    decimal LowValueThreshold,
    bool AutoApprovalEnabled,
    int RetentionDays,
    TimeOnly ReturnTime,
    string TimeZone);
