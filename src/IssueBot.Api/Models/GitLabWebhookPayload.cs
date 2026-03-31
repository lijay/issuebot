using System.Text.Json.Serialization;

namespace IssueBot.Api.Models;

public sealed class GitLabWebhookPayload
{
    [JsonPropertyName("object_kind")]
    public string ObjectKind { get; init; } = string.Empty;

    [JsonPropertyName("event_type")]
    public string EventType { get; init; } = string.Empty;

    [JsonPropertyName("user")]
    public WebhookUser User { get; init; } = new();

    [JsonPropertyName("object_attributes")]
    public ObjectAttributes ObjectAttributes { get; init; } = new();

    [JsonPropertyName("changes")]
    public WebhookChanges? Changes { get; init; }
}

public sealed class WebhookChanges
{
    [JsonPropertyName("labels")]
    public LabelChange? Labels { get; init; }
}

public sealed class LabelChange
{
    [JsonPropertyName("previous")]
    public List<WebhookLabel> Previous { get; init; } = [];

    [JsonPropertyName("current")]
    public List<WebhookLabel> Current { get; init; } = [];
}

public sealed class WebhookUser
{
    [JsonPropertyName("username")]
    public string Username { get; init; } = string.Empty;
}

public sealed class ObjectAttributes
{
    [JsonPropertyName("id")]
    public long Id { get; init; }

    [JsonPropertyName("iid")]
    public long Iid { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("state")]
    public string State { get; init; } = string.Empty;

    [JsonPropertyName("action")]
    public string Action { get; init; } = string.Empty;

    [JsonPropertyName("labels")]
    public List<WebhookLabel> Labels { get; init; } = [];

    [JsonPropertyName("project_id")]
    public long ProjectId { get; init; }

    [JsonPropertyName("author_id")]
    public long AuthorId { get; init; }
}

public sealed class WebhookLabel
{
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;
}
