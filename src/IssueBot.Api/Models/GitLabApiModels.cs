using System.Text.Json.Serialization;

namespace IssueBot.Api.Models;

public sealed class UpdateIssueRequest
{
    [JsonPropertyName("state_event")]
    public string? StateEvent { get; init; }

    [JsonPropertyName("remove_labels")]
    public string? RemoveLabels { get; init; }
}

public sealed class CreateNoteRequest
{
    [JsonPropertyName("body")]
    public string Body { get; init; } = string.Empty;
}

public sealed class GitLabIssue
{
    [JsonPropertyName("author")]
    public GitLabIssueAuthor Author { get; init; } = new();
}

public sealed class GitLabIssueAuthor
{
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;
}
