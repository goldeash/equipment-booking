namespace EquipmentBooking.Application.Common.Abstractions;

/// <summary>Answer of a language model.</summary>
/// <param name="Text">Final text of the answer.</param>
/// <param name="Model">Model that answered.</param>
/// <param name="UsedFallback">True when the primary model failed and the fallback model answered.</param>
/// <param name="InputTokens">Prompt tokens reported by the provider, if any.</param>
/// <param name="OutputTokens">Completion tokens reported by the provider, if any.</param>
public sealed record ModelCompletion(string Text, string Model, bool UsedFallback, long? InputTokens, long? OutputTokens);
