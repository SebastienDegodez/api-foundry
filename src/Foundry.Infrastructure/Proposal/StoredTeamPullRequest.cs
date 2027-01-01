using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>A pull request a team space opened as every storage mode keeps it (#1207), one JSON document each: what it was asked for, the API whose proposal it delivers, if any, and where it lives.</summary>
internal sealed record StoredTeamPullRequest(PullRequestKind Kind, string? Api, StoredPullRequest PullRequest)
{
    public static string TextOf(TeamPullRequest opened) =>
        JsonSerializer.Serialize(new StoredTeamPullRequest(opened.Origin.Kind, opened.Origin.Api?.Value, StoredPullRequest.Of(opened.Location)), StoredTeamPullRequestJson.Default.StoredTeamPullRequest);

    public static TeamPullRequest Read(string document) => JsonSerializer.Deserialize(document, StoredTeamPullRequestJson.Default.StoredTeamPullRequest)!.Opened();

    private TeamPullRequest Opened() => new(new PullRequestOrigin(Kind, Api is null ? null : new ApiName(Api)), PullRequest.Location());
}

/// <summary>The JSON of a pull request opened, generated at build time (Native AOT, no reflection).</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(StoredTeamPullRequest))]
internal sealed partial class StoredTeamPullRequestJson : JsonSerializerContext;
