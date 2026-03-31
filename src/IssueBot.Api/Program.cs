using System.Threading.Channels;
using IssueBot.Api.BackgroundServices;
using IssueBot.Api.Configuration;
using IssueBot.Api.Middleware;
using IssueBot.Api.Models;
using IssueBot.Api.Services;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.Configure<GitLabOptions>(builder.Configuration.GetSection(GitLabOptions.SectionName));
builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection(LlmOptions.SectionName));

// Channel<T> for async webhook processing
var channel = Channel.CreateUnbounded<GitLabWebhookPayload>();
builder.Services.AddSingleton(channel);
builder.Services.AddSingleton(channel.Reader);
builder.Services.AddSingleton(channel.Writer);

// Retry policy
var retryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

// GitLab API HttpClient
builder.Services.AddHttpClient<IGitLabApiService, GitLabApiService>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<GitLabOptions>>().Value;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.DefaultRequestHeaders.Add("PRIVATE-TOKEN", opts.PrivateToken);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
})
.AddPolicyHandler(retryPolicy);

// LLM HttpClient
builder.Services.AddHttpClient<ILlmService, LlmService>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<LlmOptions>>().Value;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {opts.ApiKey}");
})
.AddPolicyHandler(retryPolicy);

// Services
builder.Services.AddScoped<IWebhookProcessor, WebhookProcessor>();

// Background service
builder.Services.AddHostedService<WebhookProcessingService>();

// Controllers
builder.Services.AddControllers();

var app = builder.Build();

// Middleware
app.UseMiddleware<GitLabTokenAuthMiddleware>();
app.MapControllers();

app.Run();
