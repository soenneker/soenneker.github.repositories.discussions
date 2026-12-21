using System.Text.Json.Serialization;

namespace Soenneker.GitHub.Repositories.Discussions;

internal sealed record CreateDiscussionRequest(string Title, string Body, [property: JsonPropertyName("category_id")] long CategoryId);
