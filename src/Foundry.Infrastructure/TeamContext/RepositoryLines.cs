using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// A decision on a repository of a team space as one JSON line (A2.8), the same in the file and in the database of the state: its
/// identifier, what was done (<c>attached</c>, <c>detached</c>), the team space, the forge (<c>github</c>, <c>azure-devops</c>), the
/// repository, who decided it and when.
/// </summary>
internal static class RepositoryLines
{
    private const string Attached = "attached";
    private const string Detached = "detached";

    /// <summary>The line of this decision.</summary>
    internal static string LineOf(RepositoryDecisionId id, RepositoryDecision decision)
    {
        var ((step, (space, repository)), (person, at)) = decision;
        return JsonSerializer.Serialize(
            new RepositoryLine(id.Text, step == RepositoryStep.Attachment ? Attached : Detached, space.Value, repository.Forge.Identifier, repository.Value, person, StoreFiles.InstantText(at)),
            RepositoryLineJson.Default.RepositoryLine);
    }

    /// <summary>
    /// The decisions the lines hold, in their order. A line that cannot be read, or of a step this version does not know, is never
    /// skipped: skipping a detachment would give a repository back, and skipping an attachment would leave an API of a space without owner.
    /// </summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static RepositoryDecisions DecisionsOf(IEnumerable<string> lines) => new(lines.Select(Read).Select(DecisionOf));

    /// <summary>Whether one of the lines is the decision of this identifier.</summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static bool Keep(IEnumerable<string> lines, RepositoryDecisionId id) => lines.Any(line => Read(line).Id == id.Text);

    private static RepositoryLine Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, RepositoryLineJson.Default.RepositoryLine) is { Id: not null, Person: not null, At: not null } read
                ? read
                : throw Unreadable(null);
        }
        catch (JsonException error)
        {
            throw Unreadable(error);
        }
    }

    private static RepositoryDecision DecisionOf(RepositoryLine line)
    {
        try
        {
            return new RepositoryDecision(
                new RepositoryChange(StepOf(line.Step), new SpaceRepository(SpaceOf(line.Space), new RepositoryName(Forge.Named(line.Forge), line.Repository ?? string.Empty))),
                new RepositoryTrace(line.Person, StoreFiles.Instant(line.At)));
        }
        catch (Exception error) when (error is FormatException or RepositoryLocationInvalidException)
        {
            throw Unreadable(error);
        }
    }

    private static RepositoryStep StepOf(string? step) => step switch
    {
        Attached => RepositoryStep.Attachment,
        Detached => RepositoryStep.Detachment,
        _ => throw Unreadable(null),
    };

    private static TeamSpaceId SpaceOf(string? space) => TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space!) : throw Unreadable(null);

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on a repository of a team space cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record RepositoryLine(string Id, string Step, string Space, string Forge, string Repository, string Person, string At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RepositoryLine))]
internal sealed partial class RepositoryLineJson : JsonSerializerContext;
