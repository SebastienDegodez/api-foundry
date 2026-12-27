using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A step of a request to join a team space as one JSON line (A2.10), the same in the file and in the database of the state: the identifier of the
/// request, what was done (<c>asked</c>, <c>withdrawn</c>, <c>refused</c>), the team space, the verified address of the person, how many
/// roles they had been given there until then, who did it and when.
/// </summary>
internal static class JoinRequestLines
{
    private const string Asked = "asked";
    private const string Withdrawn = "withdrawn";
    private const string Refused = "refused";

    /// <summary>The line of this entry.</summary>
    internal static string LineOf(JoinEntry entry)
    {
        var ((step, (id, (space, person))), (trace, until)) = entry;
        return JsonSerializer.Serialize(
            new JoinRequestLine(id.Text, TextOf(step), space.Value, person.Value, until.Times, trace.Person, StoreFiles.InstantText(trace.At), until.Archivings is 0 ? null : until.Archivings), JoinRequestLineJson.Default.JoinRequestLine);
    }

    /// <summary>
    /// The entry of this line. One that cannot be read, or of a step this version does not know, is never skipped: skipping a refusal or a
    /// withdrawal would make the request wait again.
    /// </summary>
    /// <exception cref="InvalidDataException">The line cannot be read.</exception>
    internal static JoinEntry EntryOf(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, JoinRequestLineJson.Default.JoinRequestLine) is { } read ? EntryOf(read) : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw Unreadable(error);
        }
    }

    private static JoinEntry EntryOf(JoinRequestLine line) =>
        Guid.TryParse(line.Id, out var id) && TeamSpaceId.IsTeamSpace(line.Space) && PersonEmail.Named(line.Email) is { } person
            && line is { RolesGiven: { } given, Person: { } by, At: { } at }
            ? new JoinEntry(new JoinChange(StepOf(line.Step), new JoinRequest(new JoinRequestId(id), new JoinWish(new TeamSpaceId(line.Space!), person))),
                new JoinMoment(new RoleTrace(by, StoreFiles.Instant(at)), new RolesGiven(given) { Archivings = line.Archivings ?? 0 }))
            : throw Unreadable(null);

    private static string TextOf(JoinStep step) => step switch
    {
        JoinStep.Asking => Asked,
        JoinStep.Withdrawal => Withdrawn,
        _ => Refused,
    };

    private static JoinStep StepOf(string? text) => text switch
    {
        Asked => JoinStep.Asking,
        Withdrawn => JoinStep.Withdrawal,
        Refused => JoinStep.Refusal,
        _ => throw Unreadable(null),
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a request to join a team space cannot be read", cause);
}

/// <summary>One step of a request as a line. Additions only.</summary>
internal sealed record JoinRequestLine(string? Id, string? Step, string? Space, string? Email, int? RolesGiven, string? Person, string? At,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Archivings = null);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(JoinRequestLine))]
internal sealed partial class JoinRequestLineJson : JsonSerializerContext;
