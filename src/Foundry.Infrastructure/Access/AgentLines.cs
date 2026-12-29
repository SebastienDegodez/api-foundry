using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// A step of an agent as one JSON line (A6.5), the same in the file and in the database of the state: its identifier, what was done
/// (<c>asked</c>, <c>connected</c>, <c>refused</c>, <c>disconnected</c>), whose agent it is and its client, who did it and when, and for a connection the team space and the
/// permission its person ticked, and what it administers until which day when they gave it such a right.
/// </summary>
internal static class AgentLines
{
    private const string Asked = "asked";
    private const string Connected = "connected";
    private const string Refused = "refused";
    private const string Disconnected = "disconnected";

    internal static string LineOf(RoleDecisionId id, AgentEntry entry)
    {
        var (((issuer, subject), client), (answer, (by, at))) = entry;
        return JsonSerializer.Serialize(
            new AgentLine(id.Text, TextOf(answer.Step), issuer, subject, client.Id, by, StoreFiles.InstantText(at), answer.Rights?.Scope.Space.Value,
                answer.Rights is { } rights ? PersonalTokenPermissions.TextOf(rights.Scope.Permission) : null,
                answer.Rights?.Administration?.Charge.Text, answer.Rights?.Administration?.LastDay), AgentLineJson.Default.AgentLine);
    }

    /// <summary>The step of this line. One that cannot be read is never skipped: it may take a right away.</summary>
    /// <exception cref="InvalidDataException">The line cannot be read.</exception>
    internal static AgentEntry EntryOf(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, AgentLineJson.Default.AgentLine) is { } read ? EntryOf(read) : throw Unreadable(null);
        }
        catch (Exception error) when (error is JsonException or FormatException)
        {
            throw Unreadable(error);
        }
    }

    private static AgentEntry EntryOf(AgentLine line) =>
        line is { Issuer: { } issuer, Subject: { } subject, Client: { } named, By: { } by, At: { } at } && AgentClient.Named(named) is { } client
            ? new AgentEntry(new PersonAgent(new PersonId(issuer, subject), client), new AgentMoment(AnswerOf(line), new RoleTrace(by, StoreFiles.Instant(at))))
            : throw Unreadable(null);

    private static AgentAnswer AnswerOf(AgentLine line) => line.Step switch
    {
        Asked => AgentAnswer.Asking,
        Refused => AgentAnswer.Refusal,
        Disconnected => AgentAnswer.Disconnection,
        Connected when TeamSpaceId.IsTeamSpace(line.Space) && PersonalTokenPermissions.Read(line.Permission) is { } permission =>
            AgentAnswer.Connection(new AgentRights(new TokenScope(new TeamSpaceId(line.Space!), permission), AdministrationOf(line))),
        _ => throw Unreadable(null),
    };

    private static AgentAdministration? AdministrationOf(AgentLine line) => (line.Administers, line.Until) switch
    {
        (null, null) => null,
        ({ } text, { } until) when AgentCharge.Read(text) is { } charge => new AgentAdministration(charge, until),
        _ => throw Unreadable(null),
    };

    private static string TextOf(AgentStep step) => step switch
    {
        AgentStep.Asking => Asked,
        AgentStep.Connection => Connected,
        AgentStep.Disconnection => Disconnected,
        _ => Refused,
    };

    private static InvalidDataException Unreadable(Exception? cause) => new("a step of an agent cannot be read", cause);
}

/// <summary>One step of an agent as a line. Additions only.</summary>
internal sealed record AgentLine(
    string? Id, string? Step, string? Issuer, string? Subject, string? Client, string? By, string? At,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Space = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Permission = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Administers = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? Until = null);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(AgentLine))]
internal sealed partial class AgentLineJson : JsonSerializerContext;
