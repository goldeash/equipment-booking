namespace EquipmentBooking.Application.Assistant;

/// <summary>One message of the conversation with the assistant.</summary>
/// <param name="Role">user for messages of the employee, assistant for earlier replies of the assistant.</param>
/// <param name="Content">Text of the message: up to 1000 characters for the user, up to 4000 for the assistant.</param>
public sealed record AssistantMessage(string Role, string Content);
