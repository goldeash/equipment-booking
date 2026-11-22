namespace EquipmentBooking.Application.Approval;

/// <summary>Reason why a request was routed to the manager.</summary>
/// <param name="Code">Code of the routing reason, for example high_value.</param>
/// <param name="Name">Description of the reason.</param>
public sealed record RoutingReasonInfo(string Code, string Name);
