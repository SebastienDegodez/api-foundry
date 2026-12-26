using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// A decision on the assignment of an API as one JSON line (A4.1), the same in the file and in the database of the state: its
/// identifier, what was done (<c>assigned</c>, <c>withdrawn</c>), the API, the team space, who decided it and when, and the claim it
/// validates, if any (A4.5).
/// </summary>
internal static class AssignmentLines
{
    private const string Assigned = "assigned";
    private const string Withdrawn = "withdrawn";

    /// <summary>The line of this decision, and of the claim it validates, none for an API assigned directly or withdrawn.</summary>
    internal static string LineOf(ApiAssignmentDecisionId id, ApiAssignmentDecision decision, ApiClaimId? validated = null)
    {
        var ((step, (api, space)), (person, at)) = decision;
        return JsonSerializer.Serialize(
            new AssignmentLine(id.Text, step == ApiAssignmentStep.Assignment ? Assigned : Withdrawn, api.Value, space.Value, person, StoreFiles.InstantText(at), validated?.Text),
            AssignmentLineJson.Default.AssignmentLine);
    }

    /// <summary>
    /// The decisions the lines hold, in their order. A line that cannot be read, or of a step this version does not know, is never
    /// skipped: skipping an assignment would give the API back to the space of its repository, or leave it without owner.
    /// </summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static ApiAssignments DecisionsOf(IEnumerable<string> lines) => ApiAssignments.Of(lines.Select(Read).Select(DecisionOf));

    /// <summary>The claims those decisions validated, each with its decision (A4.5).</summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static IEnumerable<ApiClaimAnswer> AnswersOf(IEnumerable<string> lines) => lines.Select(Read).Where(line => line.Claim is not null)
        .Select(line => new ApiClaimAnswer(Guid.TryParse(line.Claim, out var claim) ? new ApiClaimId(claim) : throw Unreadable(null), DecisionOf(line)));

    /// <summary>Whether one of the lines is the decision of this identifier.</summary>
    /// <exception cref="InvalidDataException">A line cannot be read.</exception>
    internal static bool Keep(IEnumerable<string> lines, ApiAssignmentDecisionId id) => lines.Any(line => Read(line).Id == id.Text);

    private static AssignmentLine Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, AssignmentLineJson.Default.AssignmentLine) is { Id: not null, Api: not null, Person: not null, At: not null } read
                ? read
                : throw Unreadable(null);
        }
        catch (JsonException error)
        {
            throw Unreadable(error);
        }
    }

    private static ApiAssignmentDecision DecisionOf(AssignmentLine line)
    {
        try
        {
            return new ApiAssignmentDecision(
                new ApiAssignmentChange(StepOf(line.Step), new ApiAssignment(new ApiName(line.Api), SpaceOf(line.Space))),
                new ApiAssignmentTrace(line.Person, StoreFiles.Instant(line.At)));
        }
        catch (FormatException error)
        {
            throw Unreadable(error);
        }
    }

    private static ApiAssignmentStep StepOf(string? step) => step switch
    {
        Assigned => ApiAssignmentStep.Assignment,
        Withdrawn => ApiAssignmentStep.Withdrawal,
        _ => throw Unreadable(null),
    };

    private static TeamSpaceId SpaceOf(string? space) => TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space!) : throw Unreadable(null);

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on the assignment of an API cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record AssignmentLine(string Id, string Step, string Api, string Space, string Person, string At,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Claim = null);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(AssignmentLine))]
internal sealed partial class AssignmentLineJson : JsonSerializerContext;
