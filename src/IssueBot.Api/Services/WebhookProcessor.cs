using IssueBot.Api.Configuration;
using IssueBot.Api.Models;
using Microsoft.Extensions.Options;

namespace IssueBot.Api.Services;

public sealed class WebhookProcessor : IWebhookProcessor
{
    private readonly IGitLabApiService _gitLabApi;
    private readonly ILlmService _llmService;
    private readonly string _botUsername;
    private readonly ILogger<WebhookProcessor> _logger;

    public WebhookProcessor(
        IGitLabApiService gitLabApi,
        ILlmService llmService,
        IOptions<GitLabOptions> gitLabOptions,
        ILogger<WebhookProcessor> logger)
    {
        _gitLabApi = gitLabApi;
        _llmService = llmService;
        _botUsername = gitLabOptions.Value.BotUsername;
        _logger = logger;
    }

    public async Task ProcessAsync(GitLabWebhookPayload payload, CancellationToken ct)
    {
        // Loop guard: ignore events triggered by the bot itself
        if (string.Equals(payload.User.Username, _botUsername, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogDebug("Skipping event triggered by bot user {Username}", payload.User.Username);
            return;
        }

        if (payload.ObjectKind != "issue")
        {
            _logger.LogDebug("Ignoring non-issue event: {ObjectKind}", payload.ObjectKind);
            return;
        }

        var action = payload.ObjectAttributes.Action;

        if (action == "update")
        {
            await HandleLabelProtectionAsync(payload, ct);

            if (payload.ObjectAttributes.State == "closed")
            {
                await HandleStateEnforcementAsync(payload, ct);
            }
        }
        else if (action == "close")
        {
            await HandleStateEnforcementAsync(payload, ct);
        }
        else if (action == "open")
        {
            await HandleAiSpecReviewAsync(payload, ct);
        }
    }

    private async Task HandleStateEnforcementAsync(GitLabWebhookPayload payload, CancellationToken ct)
    {
        var attrs = payload.ObjectAttributes;
        var labels = attrs.Labels.Select(l => l.Title).ToList();

        // Only apply to Bug issues
        if (!labels.Contains("Bug"))
        {
            _logger.LogDebug("Issue #{IssueIid} is not a Bug, skipping state enforcement", attrs.Iid);
            return;
        }

        // If already verified, allow close
        if (labels.Contains("Status::4-Verified"))
        {
            _logger.LogDebug("Issue #{IssueIid} is verified, allowing close", attrs.Iid);
            return;
        }

        // Fetch author username from GitLab API (webhook payload may not include it)
        var authorUsername = await _gitLabApi.GetIssueAuthorUsernameAsync(attrs.ProjectId, attrs.Iid, ct);

        // If closed by author, allow it
        if (string.Equals(payload.User.Username, authorUsername, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogDebug("Issue #{IssueIid} closed by author, allowing", attrs.Iid);
            return;
        }

        // Reopen and comment
        _logger.LogInformation(
            "Reopening issue #{IssueIid} — closed by {User} without verification",
            attrs.Iid, payload.User.Username);

        await _gitLabApi.ReopenIssueAsync(attrs.ProjectId, attrs.Iid, ct);
        await _gitLabApi.AddCommentAsync(attrs.ProjectId, attrs.Iid,
            $"⚠️ 此 Bug 尚未通過驗證（缺少 `Status::4-Verified` 標籤），且關閉者非原作者。已自動重新開啟。\n\n" +
            $"請由原作者驗證後再關閉，或加上 `Status::4-Verified` 標籤。", ct);
    }

    private async Task HandleLabelProtectionAsync(GitLabWebhookPayload payload, CancellationToken ct)
    {
        var changes = payload.Changes?.Labels;
        if (changes is null) return;

        var previousTitles = changes.Previous.Select(l => l.Title).ToHashSet();
        var currentTitles = changes.Current.Select(l => l.Title).ToHashSet();

        // Check if Status::4-Verified was just added
        if (!currentTitles.Contains("Status::4-Verified") || previousTitles.Contains("Status::4-Verified"))
            return;

        var attrs = payload.ObjectAttributes;

        // Only protect Bug issues
        var labels = attrs.Labels.Select(l => l.Title).ToList();
        if (!labels.Contains("Bug")) return;

        // Check if the user is the original author
        var authorUsername = await _gitLabApi.GetIssueAuthorUsernameAsync(attrs.ProjectId, attrs.Iid, ct);

        if (string.Equals(payload.User.Username, authorUsername, StringComparison.OrdinalIgnoreCase))
            return;

        // Non-author added Verified label — remove it and comment
        _logger.LogInformation(
            "Removing Status::4-Verified from issue #{IssueIid} — added by {User}, not the author",
            attrs.Iid, payload.User.Username);

        await _gitLabApi.RemoveLabelAsync(attrs.ProjectId, attrs.Iid, "Status::4-Verified", ct);
        await _gitLabApi.AddCommentAsync(attrs.ProjectId, attrs.Iid,
            $"⚠️ `Status::4-Verified` 標籤只能由原作者（Issue 開單者）加上。已自動移除由 @{payload.User.Username} 新增的標籤。", ct);
    }

    private async Task HandleAiSpecReviewAsync(GitLabWebhookPayload payload, CancellationToken ct)
    {
        var attrs = payload.ObjectAttributes;
        var labels = attrs.Labels.Select(l => l.Title).ToList();

        // Only review Bug issues
        if (!labels.Contains("Bug"))
        {
            _logger.LogDebug("Issue #{IssueIid} is not a Bug, skipping AI review", attrs.Iid);
            return;
        }

        var result = await _llmService.ReviewBugSpecAsync(attrs.Title, attrs.Description ?? string.Empty, ct);

        if (!result.Trim().Equals("PASS", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("AI review found issues in issue #{IssueIid}", attrs.Iid);
            await _gitLabApi.AddCommentAsync(attrs.ProjectId, attrs.Iid,
                $"🤖 **AI 規格審查建議：**\n\n{result}", ct);
        }
        else
        {
            _logger.LogInformation("AI review passed for issue #{IssueIid}", attrs.Iid);
        }
    }
}
