namespace IssueBot.Api.Configuration;

public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public required string BaseUrl { get; init; }
    public required string ApiKey { get; init; }
    public required string Model { get; init; }
    public required string SystemPrompt { get; init; }
}
