namespace EquipmentBooking.Application.Settings;

/// <summary>New organisation wide approval settings.</summary>
/// <param name="LowValueThreshold">Low value threshold in EUR, above zero, two decimals.</param>
/// <param name="AutoApprovalEnabled">Organisation wide switch for automatic approval.</param>
/// <param name="RetentionDays">Retention period of personal data of loans, 30 to 3650 days.</param>
/// <param name="ReturnTime">Local return time on the end date (HH:mm:ss).</param>
public sealed record UpdateApprovalSettingsRequest(decimal LowValueThreshold, bool AutoApprovalEnabled, int RetentionDays, TimeOnly ReturnTime);
