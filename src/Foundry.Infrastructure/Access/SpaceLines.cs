using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A decision on a team space as one JSON line (A2.2), the same in the file and in the database of the state: its identifier, what
/// was done (<c>created</c>, <c>renamed</c>), the team space, its name from then on, who decided it and when.
/// </summary>
internal static class SpaceLines
{
    private const string Created = "created";
    private const string Renamed = "renamed";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(RoleDecisionId id, SpaceDecision decision)
    {
        var ((step, (space, name)), trace) = decision;
        return JsonSerializer.Serialize(
            new SpaceLine(id.Text, step == SpaceStep.Creation ? Created : Renamed, space.Value, name.Value, trace.Person, StoreFiles.InstantText(trace.At)),
            SpaceLineJson.Default.SpaceLine);
    }

    /// <summary>
    /// The spaces the lines give, in their order. A line of a step this version does not know, or a damaged one, stops nobody: it
    /// is not applied, and what it names stays taken (<see cref="UnappliedSpaceEntry"/>), since skipping it could free an identifier.
    /// </summary>
    internal static SpaceRegister RegisterOf(IEnumerable<string> lines)
    {
        var read = lines.Select(Read).Select(line => (Line: line, Decision: DecisionOf(line))).ToList();
        return SpaceRegister.Of(new SpaceEntries(
            [.. read.Select(entry => entry.Decision).OfType<SpaceDecision>()],
            [.. read.Where(entry => entry.Decision is null).Select(entry => new UnappliedSpaceEntry(SpaceOf(entry.Line)))]));
    }

    /// <summary>
    /// Whether the lines, read under the lock of the journal, leave this decision to append: not when they hold its identifier. One
    /// they no longer admit is refused (<see cref="SpaceRegister.Admit"/>).
    /// </summary>
    internal static bool Admit(IReadOnlyList<string> lines, RoleDecisionId id, SpaceDecision decision)
    {
        if (lines.Any(line => Read(line)?.Id == id.Text))
        {
            return false;
        }

        RegisterOf(lines).Admit(decision);
        return true;
    }

    /// <summary>What the line holds, any of its fields maybe missing; none when it is no such JSON.</summary>
    private static SpaceLine? Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, SpaceLineJson.Default.SpaceLine);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static TeamSpaceId? SpaceOf(SpaceLine? line) => TeamSpaceId.IsTeamSpace(line?.Space) ? new TeamSpaceId(line!.Space) : null;

    /// <summary>The decision of this line; none when this version cannot apply it.</summary>
    private static SpaceDecision? DecisionOf(SpaceLine? line)
    {
        if (line is not { Id: not null, Step: Created or Renamed, Person: not null, At: not null })
        {
            return null;
        }

        try
        {
            return new SpaceDecision(
                new SpaceChange(line.Step == Created ? SpaceStep.Creation : SpaceStep.Renaming, NamedSpace.Typed(line.Space, line.Name)),
                new RoleTrace(line.Person, StoreFiles.Instant(line.At)));
        }
        catch (Exception error) when (error is FormatException or SpaceIdentifierUnreadableException or SpaceNameUnreadableException)
        {
            return null;
        }
    }
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record SpaceLine(string Id, string Step, string Space, string Name, string Person, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SpaceLine))]
internal sealed partial class SpaceLineJson : JsonSerializerContext;
