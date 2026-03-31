namespace IssueBot.Api.Configuration;

public sealed class GitLabOptions
{
    public const string SectionName = "GitLab";

    public required string WebhookSecretToken { get; init; }
    public required string BaseUrl { get; init; }
    public required string PrivateToken { get; init; }
    public required string BotUsername { get; init; }
}
