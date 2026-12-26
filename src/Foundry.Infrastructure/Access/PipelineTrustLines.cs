using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A decision on a trusted pipeline as one JSON line (EP-007), the same in the file and in the database of the state: its identifier, what was done
/// (<c>authorised</c>, <c>revoked</c>), the API, the forge and the repository, who decided it and when; for an authorisation, the identifiers of the
/// repository and of its account on the forge, and the team space it rests on. Never anything of a token.
/// </summary>
internal static class PipelineTrustLines
{
    private const string Authorised = "authorised";
    private const string Revoked = "revoked";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(RoleDecisionId id, PipelineDecision decision)
    {
        var (((api, repository), grant), (person, at)) = decision;
        return JsonSerializer.Serialize(
            new PipelineTrustLine(id.Text, grant is null ? Revoked : Authorised, api.Value, repository.Forge.Identifier, repository.Value)
            {
                RepositoryId = grant?.Repository.Value,
                AccountId = grant?.Repository.Account,
                Space = grant?.Space.Value,
                Person = person,
                At = StoreFiles.InstantText(at),
            },
            PipelineTrustLineJson.Default.PipelineTrustLine);
    }

    /// <summary>
    /// The decision of this line. One that cannot be read, or of a step or a forge this version does not know, is never skipped: skipping a
    /// revocation would trust its pipeline again.
    /// </summary>
    /// <exception cref="InvalidDataException">The line cannot be read.</exception>
    internal static PipelineDecision DecisionOf(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PipelineTrustLineJson.Default.PipelineTrustLine) is { } read ? DecisionOf(read) : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException or RepositoryLocationInvalidException)
        {
            throw Unreadable(error);
        }
    }

    private static PipelineDecision DecisionOf(PipelineTrustLine line) =>
        line is { Api: { Length: > 0 } api, Repository: { } repository, Person: { } person, At: { } at } && line.Forge == Forge.GitHub.Identifier
            ? new PipelineDecision(new PipelineChange(new PipelineAccess(new ApiName(api), new RepositoryName(Forge.GitHub, repository)), GrantOf(line)), new RoleTrace(person, StoreFiles.Instant(at)))
            : throw Unreadable(null);

    private static PipelineGrant? GrantOf(PipelineTrustLine line) => line switch
    {
        { Step: Revoked } => null,
        { Step: Authorised, RepositoryId: { Length: > 0 } repository, AccountId: { Length: > 0 } account, Space: { } space } when TeamSpaceId.IsTeamSpace(space) =>
            new PipelineGrant(new ForgeRepositoryId(repository, account), new TeamSpaceId(space)),
        _ => throw Unreadable(null),
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on a trusted pipeline cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record PipelineTrustLine(string? Id, string? Step, string? Api, string? Forge, string? Repository)
{
    /// <summary>What the forge knows the repository and its account by; none for a revocation.</summary>
    public string? RepositoryId { get; init; }

    public string? AccountId { get; init; }

    /// <summary>The team space that owned the API and had the repository; none for a revocation.</summary>
    public string? Space { get; init; }

    public string? Person { get; init; }

    public string? At { get; init; }
}

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PipelineTrustLine))]
internal sealed partial class PipelineTrustLineJson : JsonSerializerContext;
