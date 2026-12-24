using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A decision on a role as one JSON line (A2.2), the same in the file and in the database of the state: its identifier, the
/// team space, the group or the address of the person, the role replaced and the new one (<c>reader</c>, <c>contributor</c>, <c>administrator</c>, absent for
/// none), the person and the instant.
/// </summary>
internal static class RoleLines
{
    /// <summary>The line of this decision on a role of this team space.</summary>
    internal static string LineOf(TeamSpaceId space, RoleDecisionId id, RoleDecision decision) => JsonSerializer.Serialize(
        new RoleLine(id.Text, space.Value, (decision.Change.Holder as GroupName)?.Value, TextOf(decision.Change.Role.From), TextOf(decision.Change.Role.To),
            decision.Trace.Person, StoreFiles.InstantText(decision.Trace.At), (decision.Change.Holder as PersonEmail)?.Value),
        RoleLineJson.Default.RoleLine);

    /// <summary>The identifier of the decision of a line.</summary>
    internal static string IdOf(string line) => Read(line).Id;

    /// <summary>
    /// The roles the lines of this team space give, in their order. A whole line that cannot be read is never skipped: skipping the
    /// withdrawal of a role would give the role back.
    /// </summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static SpaceRoles RolesOf(IEnumerable<string> lines, TeamSpaceId space) =>
        SpaceRoles.Of(space, lines.Select(Read).Where(line => line.Space == space.Value).Select(DecisionOf));

    /// <summary>The roles the lines give in every team space they name, each read as <see cref="RolesOf"/> does.</summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static InstanceRoles AllRolesOf(IEnumerable<string> lines) =>
        InstanceRoles.Of(lines.Select(Read).GroupBy(line => line.Space, StringComparer.Ordinal).Select(space => SpaceRoles.Of(SpaceOf(space.Key), space.Select(DecisionOf))));

    private static TeamSpaceId SpaceOf(string space) => TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : throw Unreadable(null);

    private static RoleLine Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, RoleLineJson.Default.RoleLine) is { Id: not null, Space: not null, Person: not null, At: not null } read
                && HolderOf(read) is not null
                ? read
                : throw Unreadable(null);
        }
        catch (JsonException error)
        {
            throw Unreadable(error);
        }
    }

    private static RoleDecision DecisionOf(RoleLine line)
    {
        try
        {
            return new RoleDecision(
                new RoleChange(HolderOf(line)!, new RoleReplacement(RoleOf(line.From), RoleOf(line.To))), new RoleTrace(line.Person, StoreFiles.Instant(line.At)));
        }
        catch (FormatException error)
        {
            throw Unreadable(error);
        }
    }

    /// <summary>The group or the person of a line; none when it names neither, or both.</summary>
    private static RoleHolder? HolderOf(RoleLine line) => (line.Group, line.Email) switch
    {
        ({ } group, null) => GroupName.Named(group),
        (null, { } email) => PersonEmail.Named(email),
        _ => null,
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on a role of a team space cannot be read", cause);

    private static string? TextOf(SpaceRole? role) => role switch
    {
        SpaceRole.Reader => "reader",
        SpaceRole.Contributor => "contributor",
        SpaceRole.Administrator => "administrator",
        _ => null,
    };

    private static SpaceRole? RoleOf(string? text) => text switch
    {
        "reader" => SpaceRole.Reader,
        "contributor" => SpaceRole.Contributor,
        "administrator" => SpaceRole.Administrator,
        null => null,
        _ => throw Unreadable(null),
    };
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record RoleLine(string Id, string Space, string? Group, string? From, string? To, string Person, string At, string? Email);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names, no role left out.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(RoleLine))]
internal sealed partial class RoleLineJson : JsonSerializerContext;
