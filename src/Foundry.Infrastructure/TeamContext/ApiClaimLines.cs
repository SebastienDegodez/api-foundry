using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// A step of a claim on an API as one JSON line (A4.4), the same in the file and in the database of the state: the identifier of the claim,
/// what was done (<c>claimed</c>, <c>withdrawn</c>, <c>refused</c>), the API, the team space, how many decisions the journals of the
/// assignments and of the repositories held until then, the repositories the API was imported from then, who did it and when; and how many times the space had been archived, none before the first time.
/// </summary>
internal static class ApiClaimLines
{
    private const string Claimed = "claimed";
    private const string Withdrawn = "withdrawn";
    private const string Refused = "refused";

    /// <summary>The line of this entry.</summary>
    internal static string LineOf(ApiClaimEntry entry)
    {
        var ((step, (id, (api, space))), ((person, at), (((assignments, repositories), importedFrom), archivings))) = entry;
        return JsonSerializer.Serialize(
            new ApiClaimLine(id.Text, TextOf(step), api.Value, space.Value, assignments, repositories,
                [.. importedFrom.Select(repository => new ImportedFromLine(repository.Forge.Identifier, repository.Value))], person, StoreFiles.InstantText(at), archivings is 0 ? null : archivings),
            ApiClaimLineJson.Default.ApiClaimLine);
    }

    /// <summary>
    /// The entry of this line. One that cannot be read, or of a step this version does not know, is never skipped: skipping a refusal or a
    /// withdrawal would make the claim wait again.
    /// </summary>
    /// <exception cref="InvalidDataException">The line cannot be read.</exception>
    internal static ApiClaimEntry EntryOf(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, ApiClaimLineJson.Default.ApiClaimLine) is { } read ? EntryOf(read) : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException or RepositoryLocationInvalidException)
        {
            throw Unreadable(error);
        }
    }

    private static ApiClaimEntry EntryOf(ApiClaimLine line) =>
        Guid.TryParse(line.Id, out var id) && TeamSpaceId.IsTeamSpace(line.Space)
            && line is { Api: { } api, Assignments: { } assignments, Repositories: { } repositories, ImportedFrom: { } importedFrom, Person: { } person, At: { } at }
            ? new ApiClaimEntry(new ApiClaimChange(StepOf(line.Step), new ApiClaim(new ApiClaimId(id), new ApiAssignment(new ApiName(api), new TeamSpaceId(line.Space!)))),
                new ApiClaimMoment(new ApiAssignmentTrace(person, StoreFiles.Instant(at)),
                    new ApiClaimPoint(new OwnershipPoint(new OwnershipDecisionCount(assignments, repositories), [.. importedFrom.Select(RepositoryOf)]), line.Archivings ?? 0)))
            : throw Unreadable(null);

    private static RepositoryName RepositoryOf(ImportedFromLine? line) =>
        line is { Forge: { } forge, Repository: { } repository } ? new RepositoryName(Forge.Named(forge), repository) : throw Unreadable(null);

    private static string TextOf(ApiClaimStep step) => step switch
    {
        ApiClaimStep.Claim => Claimed,
        ApiClaimStep.Withdrawal => Withdrawn,
        _ => Refused,
    };

    private static ApiClaimStep StepOf(string? text) => text switch
    {
        Claimed => ApiClaimStep.Claim,
        Withdrawn => ApiClaimStep.Withdrawal,
        Refused => ApiClaimStep.Refusal,
        _ => throw Unreadable(null),
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a claim on an API cannot be read", cause);
}

/// <summary>One step of a claim as a line. Additions only.</summary>
internal sealed record ApiClaimLine(
    string? Id, string? Step, string? Api, string? Space, int? Assignments, int? Repositories, IReadOnlyList<ImportedFromLine?>? ImportedFrom, string? Person, string? At,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Archivings = null);

/// <summary>A repository the API was imported from: its forge (<c>github</c>, <c>azure-devops</c>) and its name.</summary>
internal sealed record ImportedFromLine(string? Forge, string? Repository);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ApiClaimLine))]
internal sealed partial class ApiClaimLineJson : JsonSerializerContext;
