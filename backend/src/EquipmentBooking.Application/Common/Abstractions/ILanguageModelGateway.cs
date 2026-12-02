using Microsoft.Extensions.AI;

namespace EquipmentBooking.Application.Common.Abstractions;

/// <summary>
/// Access to the language models of the provider. The implementation chooses the model for the task, falls
/// back to the next model when one is unavailable, invokes the tools given in the options and applies
/// timeouts; the business logic never depends on a concrete provider.
/// </summary>
public interface ILanguageModelGateway
{
    /// <summary>True when a provider is configured.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Runs the conversation; throws ServiceUnavailableException when no model can answer. beforeAttempt runs before
    /// each model of the chain, so state collected by tools during a failed attempt can be discarded.
    /// </summary>
    Task<ModelCompletion> CompleteAsync(
        ModelTask task,
        IList<ChatMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken,
        Action? beforeAttempt = null);

    /// <summary>Probability from 0 to 1 that the text is a prompt injection or jailbreak; null when the guard model cannot answer.</summary>
    Task<double?> ScoreInjectionAsync(string text, CancellationToken cancellationToken);
}
