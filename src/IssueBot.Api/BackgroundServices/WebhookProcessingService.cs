using System.Threading.Channels;
using IssueBot.Api.Models;
using IssueBot.Api.Services;

namespace IssueBot.Api.BackgroundServices;

public sealed class WebhookProcessingService : BackgroundService
{
    private readonly ChannelReader<GitLabWebhookPayload> _reader;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WebhookProcessingService> _logger;

    public WebhookProcessingService(
        ChannelReader<GitLabWebhookPayload> reader,
        IServiceScopeFactory scopeFactory,
        ILogger<WebhookProcessingService> logger)
    {
        _reader = reader;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Webhook processing service started");

        await foreach (var payload in _reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<IWebhookProcessor>();
                await processor.ProcessAsync(payload, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing webhook for issue #{IssueIid}",
                    payload.ObjectAttributes?.Iid);
            }
        }
    }
}
