namespace EquipmentBooking.Infrastructure.Ai;

/// <summary>Language model provider settings (configuration section "LanguageModels").</summary>
public sealed class LanguageModelOptions
{
    public const string SectionName = "LanguageModels";

    /// <summary>OpenAI compatible endpoint of the provider.</summary>
    public string BaseUrl { get; init; } = "https://api.groq.com/openai/v1";

    /// <summary>API key; without it the assistant is unavailable and every request is routed to a manager.</summary>
    public string? ApiKey { get; init; }

    /// <summary>Primary model of the catalogue assistant (tool calling).</summary>
    public string ChatModel { get; init; } = "openai/gpt-oss-120b";

    /// <summary>Models tried in order when the primary chat model fails or is rate limited; each has its own rate limit at the provider.</summary>
    public string[] ChatFallbackModels { get; init; } = ["openai/gpt-oss-20b", "qwen/qwen3.8-27b"];

    /// <summary>Upper limit of output tokens per request for models whose provider limit is lower than the limit the caller asks for.</summary>
    public Dictionary<string, int> MaxOutputTokensByModel { get; init; } = new(StringComparer.Ordinal) { ["qwen/qwen3.8-27b"] = 800 };

    /// <summary>Small and fast model of the purpose check (JSON answer).</summary>
    public string PurposeModel { get; init; } = "openai/gpt-oss-20b";

    /// <summary>Model used when the purpose model fails.</summary>
    public string PurposeFallbackModel { get; init; } = "openai/gpt-oss-120b";

    /// <summary>Classifier that scores prompt injection and jailbreak attempts.</summary>
    public string GuardModel { get; init; } = "meta-llama/llama-prompt-guard-2-86m";

    /// <summary>Time limit of one model attempt, including its tool rounds, in seconds.</summary>
    public int TimeoutSeconds { get; init; } = 7;

    /// <summary>Time limit of the whole chain of models for one answer, in seconds.</summary>
    public int TotalTimeoutSeconds { get; init; } = 9;

    /// <summary>Time limit of the guard model, in seconds; without its score only the pattern filter applies.</summary>
    public int GuardTimeoutSeconds { get; init; } = 3;

    /// <summary>Maximum tool calls in one answer.</summary>
    public int MaxToolIterations { get; init; } = 4;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
