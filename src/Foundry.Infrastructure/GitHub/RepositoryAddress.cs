using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.GitHub;

/// <summary>Where GitHub answers of a repository: at its name, or at its identifier once GitHub said that it was renamed.</summary>
internal sealed record RepositoryAddress(RepositoryName Name, long? Id)
{
    public string Path => Id is { } id ? "/repositories/" + id.ToString(CultureInfo.InvariantCulture) : "/repos/" + Name.Value;

    /// <summary>What limits a token to this repository alone: <c>repositories</c>, its name without its owner, or <c>repository_ids</c>.</summary>
    public KeyValuePair<string, JsonNode?> Limit() => Id is { } id
        ? new("repository_ids", new JsonArray(id))
        : new("repositories", new JsonArray(Name.Value[(Name.Value.LastIndexOf('/') + 1)..]));
}
