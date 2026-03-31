using System.Net.Http.Json;
using IssueBot.Api.Models;

namespace IssueBot.Api.Services;

public sealed class GitLabApiService : IGitLabApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GitLabApiService> _logger;

    public GitLabApiService(HttpClient httpClient, ILogger<GitLabApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task ReopenIssueAsync(long projectId, long issueIid, CancellationToken ct)
    {
        var request = new UpdateIssueRequest { StateEvent = "reopen" };
        var response = await _httpClient.PutAsJsonAsync(
            $"/api/v4/projects/{projectId}/issues/{issueIid}", request, ct);

        response.EnsureSuccessStatusCode();
        _logger.LogInformation("Reopened issue {ProjectId}#{IssueIid}", projectId, issueIid);
    }

    public async Task AddCommentAsync(long projectId, long issueIid, string body, CancellationToken ct)
    {
        var request = new CreateNoteRequest { Body = body };
        var response = await _httpClient.PostAsJsonAsync(
            $"/api/v4/projects/{projectId}/issues/{issueIid}/notes", request, ct);

        response.EnsureSuccessStatusCode();
        _logger.LogInformation("Added comment to issue {ProjectId}#{IssueIid}", projectId, issueIid);
    }

    public async Task<string> GetIssueAuthorUsernameAsync(long projectId, long issueIid, CancellationToken ct)
    {
        var issue = await _httpClient.GetFromJsonAsync<GitLabIssue>(
            $"/api/v4/projects/{projectId}/issues/{issueIid}", ct);

        return issue?.Author.Username ?? string.Empty;
    }

    public async Task RemoveLabelAsync(long projectId, long issueIid, string labelName, CancellationToken ct)
    {
        var request = new UpdateIssueRequest { RemoveLabels = labelName };
        var response = await _httpClient.PutAsJsonAsync(
            $"/api/v4/projects/{projectId}/issues/{issueIid}", request, ct);

        response.EnsureSuccessStatusCode();
        _logger.LogInformation("Removed label '{Label}' from issue {ProjectId}#{IssueIid}", labelName, projectId, issueIid);
    }
}
