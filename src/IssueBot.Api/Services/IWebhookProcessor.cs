using IssueBot.Api.Models;

namespace IssueBot.Api.Services;

public interface IWebhookProcessor
{
    Task ProcessAsync(GitLabWebhookPayload payload, CancellationToken ct);
}
