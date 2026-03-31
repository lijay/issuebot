using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using IssueBot.Api.Configuration;
using Microsoft.Extensions.Options;

namespace IssueBot.Api.Services;

public sealed class LlmService : ILlmService
{
    private readonly HttpClient _httpClient;
    private readonly LlmOptions _options;
    private readonly ILogger<LlmService> _logger;

    public LlmService(HttpClient httpClient, IOptions<LlmOptions> options, ILogger<LlmService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> ReviewBugSpecAsync(string title, string description, CancellationToken ct)
    {
        var request = new ChatCompletionRequest
        {
            Model = _options.Model,
            Messages =
            [
                new ChatMessage { Role = "system", Content = _options.SystemPrompt },
                new ChatMessage { Role = "user", Content = $"標題：{title}\n\n描述：\n{description}" }
            ]
        };

        var response = await _httpClient.PostAsJsonAsync("/v1/chat/completions", request, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(ct);
        var content = result?.Choices.FirstOrDefault()?.Message.Content ?? string.Empty;

        _logger.LogInformation("LLM review result: {Result}", content);
        return content;
    }
}

internal sealed class ChatCompletionRequest
{
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    [JsonPropertyName("messages")]
    public List<ChatMessage> Messages { get; init; } = [];
}

internal sealed class ChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; init; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; init; } = string.Empty;
}

internal sealed class ChatCompletionResponse
{
    [JsonPropertyName("choices")]
    public List<ChatChoice> Choices { get; init; } = [];
}

internal sealed class ChatChoice
{
    [JsonPropertyName("message")]
    public ChatMessage Message { get; init; } = new();
}
