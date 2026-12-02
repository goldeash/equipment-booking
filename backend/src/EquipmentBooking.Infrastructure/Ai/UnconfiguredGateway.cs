using EquipmentBooking.Application.Common.Abstractions;
using EquipmentBooking.Application.Common.Errors;
using Microsoft.Extensions.AI;

namespace EquipmentBooking.Infrastructure.Ai;

/// <summary>Gateway used while no language model provider is configured: the assistant reports itself unavailable.</summary>
public sealed class UnconfiguredGateway : ILanguageModelGateway
{
    public bool IsConfigured => false;

    public Task<ModelCompletion> CompleteAsync(
        ModelTask task,
        IList<ChatMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken,
        Action? beforeAttempt = null) =>
        throw new ServiceUnavailableException(ErrorCodes.AssistantUnavailable, "The assistant is not available. Use the catalogue search instead.");

    public Task<double?> ScoreInjectionAsync(string text, CancellationToken cancellationToken) => Task.FromResult<double?>(null);
}
