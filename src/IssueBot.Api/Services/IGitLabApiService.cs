namespace IssueBot.Api.Services;

public interface IGitLabApiService
{
    Task ReopenIssueAsync(long projectId, long issueIid, CancellationToken ct);
    Task AddCommentAsync(long projectId, long issueIid, string body, CancellationToken ct);
    Task<string> GetIssueAuthorUsernameAsync(long projectId, long issueIid, CancellationToken ct);
    Task RemoveLabelAsync(long projectId, long issueIid, string labelName, CancellationToken ct);
}
