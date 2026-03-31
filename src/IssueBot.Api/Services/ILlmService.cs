namespace IssueBot.Api.Services;

public interface ILlmService
{
    Task<string> ReviewBugSpecAsync(string title, string description, CancellationToken ct);
}
