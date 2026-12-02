namespace EquipmentBooking.Application.Common.Abstractions;

/// <summary>Kind of work given to a language model; each kind has its own primary and fallback model.</summary>
public enum ModelTask
{
    /// <summary>Conversation with tool calls in the catalogue assistant.</summary>
    Chat,

    /// <summary>Short classification of the purpose of a request with a JSON answer.</summary>
    PurposeCheck,
}
