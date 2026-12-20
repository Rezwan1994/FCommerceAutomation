namespace BizPilotAI.Application.Abstractions;

public sealed record AiChatMessage(
    string Role,
    string? Content,
    string? ToolCallId = null,
    string? Name = null,
    List<AiToolCall>? ToolCalls = null,
    string? ImageUrl = null);

public sealed record AiToolDefinition(
    string Name,
    string Description,
    string ParametersJsonSchema);

public sealed record AiToolCall(
    string Id,
    string Name,
    string ArgumentsJson);

public sealed record AiCompletionRequest(
    List<AiChatMessage> Messages,
    List<AiToolDefinition>? Tools = null,
    int MaxCompletionTokens = 1024,
    bool JsonMode = false);

public sealed record AiCompletionResult(
    string? Content,
    List<AiToolCall> ToolCalls,
    string FinishReason,
    string Provider,
    string Model,
    int InputTokens,
    int OutputTokens,
    decimal EstimatedCostUsd);

public interface IAiProvider
{
    string ProviderName { get; }
    string ModelName { get; }

    Task<AiCompletionResult> GenerateAsync(
        AiCompletionRequest request,
        CancellationToken cancellationToken = default);

    Task<float[]?> CreateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default);
}
