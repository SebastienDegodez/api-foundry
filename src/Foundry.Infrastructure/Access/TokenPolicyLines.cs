using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A decision on what the instance allows its personal tokens as one JSON line (A6.2), the same in the file and in the database of the state: its
/// identifier, the whole policy it leaves (whether they are open, the days of the longest one, the strongest permission), who decided it and when.
/// </summary>
internal static class TokenPolicyLines
{
    internal static string LineOf(RoleDecisionId id, TokenPolicyDecision decision)
    {
        var ((open, (longest, strongest)), (person, at)) = decision;
        return JsonSerializer.Serialize(
            new TokenPolicyLine(id.Text, open, longest.Days, PersonalTokenPermissions.TextOf(strongest), person, StoreFiles.InstantText(at)), TokenPolicyLineJson.Default.TokenPolicyLine);
    }

    /// <summary>The decision of this line. One that cannot be read is never skipped: it may close the tokens.</summary>
    /// <exception cref="InvalidDataException">The line cannot be read.</exception>
    internal static TokenPolicyDecision DecisionOf(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, TokenPolicyLineJson.Default.TokenPolicyLine) is { } read ? DecisionOf(read) : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException or TokenDurationRefusedException)
        {
            throw Unreadable(error);
        }
    }

    private static TokenPolicyDecision DecisionOf(TokenPolicyLine line) =>
        line is { Open: { } open, Person: { } by, At: { } at } && PersonalTokenPermissions.Read(line.StrongestPermission) is { } strongest
            ? new TokenPolicyDecision(new TokenPolicy(open, new TokenBounds(TokenDuration.OfDays(line.LongestDays), strongest)), new RoleTrace(by, StoreFiles.Instant(at)))
            : throw Unreadable(null);

    private static InvalidDataException Unreadable(Exception? cause) => new("a decision on the personal tokens cannot be read", cause);
}

/// <summary>One decision as a line. Additions only.</summary>
internal sealed record TokenPolicyLine(string? Id, bool? Open, int? LongestDays, string? StrongestPermission, string? Person, string? At);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(TokenPolicyLine))]
internal sealed partial class TokenPolicyLineJson : JsonSerializerContext;
