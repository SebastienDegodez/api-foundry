using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// A decision on the validation by another team as one JSON line (A4.7), the same in the file and in the database of the state: its identifier,
/// whether it is active from then on, who decided it and when.
/// </summary>
internal static class OtherTeamValidationLines
{
    internal static string LineOf(OtherTeamValidationDecisionId id, OtherTeamValidationDecision decision)
    {
        var (active, (person, at)) = decision;
        return JsonSerializer.Serialize(
            new OtherTeamValidationLine(id.Text, active, person, StoreFiles.InstantText(at)), OtherTeamValidationLineJson.Default.OtherTeamValidationLine);
    }

    /// <summary>The decision of this line. One that cannot be read is never skipped: it may disable the validation.</summary>
    /// <exception cref="InvalidDataException">The line cannot be read.</exception>
    internal static OtherTeamValidationDecision DecisionOf(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, OtherTeamValidationLineJson.Default.OtherTeamValidationLine) is { Active: { } active, Person: { } person, At: { } at }
                ? new OtherTeamValidationDecision(active, new ApiAssignmentTrace(person, StoreFiles.Instant(at)))
                : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw Unreadable(error);
        }
    }

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on the validation by another team cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record OtherTeamValidationLine(string? Id, bool? Active, string? Person, string? At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(OtherTeamValidationLine))]
internal sealed partial class OtherTeamValidationLineJson : JsonSerializerContext;
