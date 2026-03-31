using System.Threading.Channels;
using IssueBot.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace IssueBot.Api.Controllers;

[ApiController]
[Route("api/webhook")]
public class WebhookController : ControllerBase
{
    private readonly ChannelWriter<GitLabWebhookPayload> _writer;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(ChannelWriter<GitLabWebhookPayload> writer, ILogger<WebhookController> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    [HttpPost("gitlab")]
    public async Task<IActionResult> ReceiveGitLabWebhook([FromBody] GitLabWebhookPayload payload)
    {
        _logger.LogInformation(
            "Received GitLab webhook: {ObjectKind} {Action} from {User}",
            payload.ObjectKind,
            payload.ObjectAttributes.Action,
            payload.User.Username);

        await _writer.WriteAsync(payload);
        return Ok();
    }
}
