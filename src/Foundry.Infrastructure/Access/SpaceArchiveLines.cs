using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A decision on the archiving of a team space as one JSON line (A2.2), the same in the file and in the database of the state: its identifier,
/// what was done (<c>archived</c>, <c>restored</c>), the team space, who decided it and when.
/// </summary>
internal static class SpaceArchiveLines
{
    private const string Archived = "archived";
    private const string Restored = "restored";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(RoleDecisionId id, SpaceArchiveDecision decision)
    {
        var ((step, space), (person, at)) = decision;
        return JsonSerializer.Serialize(
            new SpaceArchiveLine(id.Text, step == SpaceArchiveStep.Archiving ? Archived : Restored, space.Value, person, StoreFiles.InstantText(at)), SpaceArchiveLineJson.Default.SpaceArchiveLine);
    }

    /// <summary>
    /// The decisions the lines hold, in their order. A line that cannot be read, or of a step this version does not know, is never skipped:
    /// skipping an archiving would open the space again.
    /// </summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static SpaceArchives DecisionsOf(IEnumerable<string> lines) => SpaceArchives.Of([.. lines.Select(Read).Select(DecisionOf)]);

    /// <summary>Whether one of the lines is the decision of this identifier.</summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static bool Keep(IEnumerable<string> lines, RoleDecisionId id) => lines.Any(line => Read(line).Id == id.Text);

    private static SpaceArchiveLine Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, SpaceArchiveLineJson.Default.SpaceArchiveLine) ?? throw Unreadable(null);
        }
        catch (JsonException error)
        {
            throw Unreadable(error);
        }
    }

    private static SpaceArchiveDecision DecisionOf(SpaceArchiveLine line)
    {
        if (line is not { Id: not null, Person: { } person, At: { } at } || !TeamSpaceId.IsTeamSpace(line.Space))
        {
            throw Unreadable(null);
        }

        try
        {
            return new SpaceArchiveDecision(new SpaceArchiveChange(StepOf(line.Step), new TeamSpaceId(line.Space!)), new RoleTrace(person, StoreFiles.Instant(at)));
        }
        catch (FormatException error)
        {
            throw Unreadable(error);
        }
    }

    private static SpaceArchiveStep StepOf(string? step) => step switch
    {
        Archived => SpaceArchiveStep.Archiving,
        Restored => SpaceArchiveStep.Restoration,
        _ => throw Unreadable(null),
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on the archiving of a team space cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record SpaceArchiveLine(string? Id, string? Step, string? Space, string? Person, string? At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SpaceArchiveLine))]
internal sealed partial class SpaceArchiveLineJson : JsonSerializerContext;
