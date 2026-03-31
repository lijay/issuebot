using IssueBot.Api.Configuration;
using Microsoft.Extensions.Options;

namespace IssueBot.Api.Middleware;

public sealed class GitLabTokenAuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _expectedToken;

    public GitLabTokenAuthMiddleware(RequestDelegate next, IOptions<GitLabOptions> options)
    {
        _next = next;
        _expectedToken = options.Value.WebhookSecretToken;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api/webhook"))
        {
            if (!context.Request.Headers.TryGetValue("X-Gitlab-Token", out var token)
                || token != _expectedToken)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
        }

        await _next(context);
    }
}
