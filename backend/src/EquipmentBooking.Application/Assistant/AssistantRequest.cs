namespace EquipmentBooking.Application.Assistant;

/// <summary>Conversation sent to the assistant; the last message is the new question of the user.</summary>
/// <param name="Messages">Messages of the conversation in order, 1 to 20; the last one has the role user.</param>
public sealed record AssistantRequest(IReadOnlyList<AssistantMessage> Messages);
