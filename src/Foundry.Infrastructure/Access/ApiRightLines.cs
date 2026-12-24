using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A decision on a single API as one JSON line (A2.2), the same in the file and in the database of the state: its identifier, the
/// team space, the group or the address of the person, the API, the right replaced and the new one (<c>read</c>, <c>modify</c>,
/// <c>manage</c>, absent for none), who decided it and when.
/// </summary>
internal static class ApiRightLines
{
    /// <summary>The line of this decision on an API of this team space.</summary>
    internal static string LineOf(TeamSpaceId space, RoleDecisionId id, ApiRightDecision decision)
    {
        var ((holder, api), right) = decision.Change;
        return JsonSerializer.Serialize(
            new ApiRightLine(id.Text, space.Value, (holder as GroupName)?.Value, (holder as PersonEmail)?.Value, api.Value, TextOf(right.From), TextOf(right.To),
                decision.Trace.Person, StoreFiles.InstantText(decision.Trace.At)),
            ApiRightLineJson.Default.ApiRightLine);
    }

    /// <summary>The identifier of the decision of a line.</summary>
    internal static string IdOf(string line) => Read(line).Id;

    /// <summary>
    /// The rights the lines of this team space give, in their order. A whole line that cannot be read is never skipped: skipping
    /// the withdrawal of a right would give it back.
    /// </summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static ApiRights RightsOf(IEnumerable<string> lines, TeamSpaceId space) =>
        ApiRights.Of(space, lines.Select(Read).Where(line => line.Space == space.Value).Select(DecisionOf));

    /// <summary>The rights the lines give in every team space they name, each read as <see cref="RightsOf"/> does.</summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static IReadOnlyList<ApiRights> AllRightsOf(IEnumerable<string> lines) =>
        [.. lines.Select(Read).GroupBy(line => line.Space, StringComparer.Ordinal).Select(space => ApiRights.Of(SpaceOf(space.Key), space.Select(DecisionOf)))];

    private static TeamSpaceId SpaceOf(string space) => TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : throw Unreadable(null);

    private static ApiRightLine Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, ApiRightLineJson.Default.ApiRightLine) is { Id: not null, Space: not null, Api: not null, Person: not null, At: not null } read
                ? read
                : throw Unreadable(null);
        }
        catch (JsonException error)
        {
            throw Unreadable(error);
        }
    }

    private static ApiRightDecision DecisionOf(ApiRightLine line)
    {
        try
        {
            return new ApiRightDecision(
                new ApiRightChange(new HeldApi(HolderOf(line), new ApiName(line.Api)), new ApiRightReplacement(RightOf(line.From), RightOf(line.To))),
                new RoleTrace(line.Person, StoreFiles.Instant(line.At)));
        }
        catch (FormatException error)
        {
            throw Unreadable(error);
        }
    }

    /// <summary>The group or the person of a line, which names one of them, never both.</summary>
    private static RoleHolder HolderOf(ApiRightLine line) => (line.Group, line.Email) switch
    {
        ({ } group, null) => GroupName.Named(group),
        (null, { } email) => (RoleHolder?)PersonEmail.Named(email),
        _ => null,
    } ?? throw Unreadable(null);

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on a right on an API cannot be read", cause);

    private static string? TextOf(ApiRight? right) => right switch
    {
        ApiRight.Read => "read",
        ApiRight.Modify => "modify",
        ApiRight.Manage => "manage",
        _ => null,
    };

    private static ApiRight? RightOf(string? text) => text switch
    {
        "read" => ApiRight.Read,
        "modify" => ApiRight.Modify,
        "manage" => ApiRight.Manage,
        null => null,
        _ => throw Unreadable(null),
    };
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record ApiRightLine(string Id, string Space, string? Group, string? Email, string Api, string? From, string? To, string Person, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names, no right left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ApiRightLine))]
internal sealed partial class ApiRightLineJson : JsonSerializerContext;
