using IssueBot.Api.Configuration;
using IssueBot.Api.Models;
using IssueBot.Api.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace IssueBot.Api.Tests.Services;

public class WebhookProcessorTests
{
    private readonly Mock<IGitLabApiService> _gitLabApiMock = new();
    private readonly Mock<ILlmService> _llmServiceMock = new();
    private readonly Mock<ILogger<WebhookProcessor>> _loggerMock = new();
    private readonly WebhookProcessor _processor;

    private const string BotUsername = "qa-bot";

    public WebhookProcessorTests()
    {
        var options = Options.Create(new GitLabOptions
        {
            WebhookSecretToken = "test-token",
            BaseUrl = "https://gitlab.example.com",
            PrivateToken = "test-private-token",
            BotUsername = BotUsername
        });

        _processor = new WebhookProcessor(_gitLabApiMock.Object, _llmServiceMock.Object, options, _loggerMock.Object);
    }

    [Fact]
    public async Task ProcessAsync_BotUser_SkipsProcessing()
    {
        var payload = CreatePayload(username: BotUsername, action: "open");

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.VerifyNoOtherCalls();
        _llmServiceMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ProcessAsync_NonIssueEvent_SkipsProcessing()
    {
        var payload = CreatePayload(objectKind: "merge_request", action: "open");

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.VerifyNoOtherCalls();
        _llmServiceMock.VerifyNoOtherCalls();
    }

    // --- Rule 1: State Enforcement ---

    [Fact]
    public async Task Rule1_BugClosedByNonAuthorWithoutVerified_ReopensAndComments()
    {
        var payload = CreatePayload(
            action: "close",
            state: "closed",
            username: "closer-user",
            labels: ["Bug"]);

        _gitLabApiMock
            .Setup(x => x.GetIssueAuthorUsernameAsync(1, 42, It.IsAny<CancellationToken>()))
            .ReturnsAsync("original-author");

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.ReopenIssueAsync(1, 42, It.IsAny<CancellationToken>()), Times.Once);
        _gitLabApiMock.Verify(x => x.AddCommentAsync(1, 42, It.Is<string>(s => s.Contains("Status::4-Verified")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Rule1_BugClosedByAuthor_AllowsClose()
    {
        var payload = CreatePayload(
            action: "close",
            state: "closed",
            username: "original-author",
            labels: ["Bug"]);

        _gitLabApiMock
            .Setup(x => x.GetIssueAuthorUsernameAsync(1, 42, It.IsAny<CancellationToken>()))
            .ReturnsAsync("original-author");

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.ReopenIssueAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Rule1_BugClosedWithVerifiedLabel_AllowsClose()
    {
        var payload = CreatePayload(
            action: "close",
            state: "closed",
            username: "other-user",
            labels: ["Bug", "Status::4-Verified"]);

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.ReopenIssueAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Rule1_NonBugIssueClosed_SkipsEnforcement()
    {
        var payload = CreatePayload(
            action: "close",
            state: "closed",
            username: "some-user",
            labels: ["Feature"]);

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.VerifyNoOtherCalls();
    }

    // --- Rule 2: AI Spec Review ---

    [Fact]
    public async Task Rule2_NewBugIssue_LlmReturnsPass_NoComment()
    {
        var payload = CreatePayload(action: "open", labels: ["Bug"]);

        _llmServiceMock
            .Setup(x => x.ReviewBugSpecAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("PASS");

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.AddCommentAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Rule2_NewBugIssue_LlmReturnsFeedback_PostsComment()
    {
        var payload = CreatePayload(action: "open", labels: ["Bug"]);
        var feedback = "缺少重現步驟";

        _llmServiceMock
            .Setup(x => x.ReviewBugSpecAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.AddCommentAsync(1, 42, It.Is<string>(s => s.Contains(feedback) && s.Contains("AI 規格審查")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Rule2_NonBugNewIssue_SkipsReview()
    {
        var payload = CreatePayload(action: "open", labels: ["Feature"]);

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _llmServiceMock.VerifyNoOtherCalls();
    }

    // --- Rule 3: Label Protection ---

    [Fact]
    public async Task Rule3_NonAuthorAddsVerifiedLabel_RemovesLabelAndComments()
    {
        var payload = CreatePayload(
            action: "update",
            username: "other-user",
            labels: ["Bug", "Status::4-Verified"],
            labelChanges: (["Bug"], ["Bug", "Status::4-Verified"]));

        _gitLabApiMock
            .Setup(x => x.GetIssueAuthorUsernameAsync(1, 42, It.IsAny<CancellationToken>()))
            .ReturnsAsync("original-author");

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.RemoveLabelAsync(1, 42, "Status::4-Verified", It.IsAny<CancellationToken>()), Times.Once);
        _gitLabApiMock.Verify(x => x.AddCommentAsync(1, 42, It.Is<string>(s => s.Contains("原作者")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Rule3_AuthorAddsVerifiedLabel_Allows()
    {
        var payload = CreatePayload(
            action: "update",
            username: "original-author",
            labels: ["Bug", "Status::4-Verified"],
            labelChanges: (["Bug"], ["Bug", "Status::4-Verified"]));

        _gitLabApiMock
            .Setup(x => x.GetIssueAuthorUsernameAsync(1, 42, It.IsAny<CancellationToken>()))
            .ReturnsAsync("original-author");

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.RemoveLabelAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Rule3_NonBugIssue_SkipsLabelProtection()
    {
        var payload = CreatePayload(
            action: "update",
            username: "other-user",
            labels: ["Feature", "Status::4-Verified"],
            labelChanges: (["Feature"], ["Feature", "Status::4-Verified"]));

        await _processor.ProcessAsync(payload, CancellationToken.None);

        _gitLabApiMock.Verify(x => x.RemoveLabelAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- Helpers ---

    private static GitLabWebhookPayload CreatePayload(
        string objectKind = "issue",
        string action = "open",
        string state = "opened",
        string username = "test-user",
        List<string>? labels = null,
        (List<string> previous, List<string> current)? labelChanges = null)
    {
        return new GitLabWebhookPayload
        {
            ObjectKind = objectKind,
            EventType = objectKind,
            User = new WebhookUser { Username = username },
            ObjectAttributes = new ObjectAttributes
            {
                Id = 100,
                Iid = 42,
                Title = "Test Bug",
                Description = "Some bug description",
                State = state,
                Action = action,
                ProjectId = 1,
                AuthorId = 999,
                Labels = (labels ?? ["Bug"]).Select(l => new WebhookLabel { Title = l }).ToList()
            },
            Changes = labelChanges is null ? null : new WebhookChanges
            {
                Labels = new LabelChange
                {
                    Previous = labelChanges.Value.previous.Select(l => new WebhookLabel { Title = l }).ToList(),
                    Current = labelChanges.Value.current.Select(l => new WebhookLabel { Title = l }).ToList()
                }
            }
        };
    }
}
