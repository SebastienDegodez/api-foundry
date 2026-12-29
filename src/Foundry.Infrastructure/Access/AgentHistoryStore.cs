using System.Collections.Concurrent;
using System.Data.Common;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls of the agents (A6.11), one JSON line each, the same in the files and in the database of the state: when, the operation, what it is about, the
/// right used and what became of it. While they cannot be read, the history is refused (<see cref="AgentHistoryUnreadableException"/>), and nothing else.
/// </summary>
internal sealed class AgentHistoryStore(IAgentCallLines lines) : IAgentHistoryGateway
{
    /// <summary>The last day of each agent known to be full: its next calls do not reach the storage.</summary>
    private readonly ConcurrentDictionary<TokenFingerprint, DateOnly> full = new();

    public async Task KeepAsync(PersonAgent agent, AgentHistoryEntry entry, CancellationToken cancellationToken)
    {
        var (named, day) = (AgentFingerprint.Of(agent), AgentHistory.DayOf(entry.At));
        if (full.TryGetValue(named, out var ended) && ended == day)
        {
            return;
        }

        if (!await lines.AppendAsync(named, day, LineOf(entry), cancellationToken).ConfigureAwait(false))
        {
            full[named] = day;
        }
    }

    public Task ForgetAsync(DateTimeOffset now, CancellationToken cancellationToken) => lines.ForgetAsync(AgentHistory.OldestKept(now), cancellationToken);

    public async Task<AgentHistoryRead> ReadAsync(PersonAgent agent, DateTimeOffset now, AgentHistoryRows rows, CancellationToken cancellationToken)
    {
        try
        {
            var (read, total) = await lines.ReadAsync(AgentFingerprint.Of(agent), AgentHistory.OldestKept(now), rows.Before, rows.Most, cancellationToken).ConfigureAwait(false);
            return new AgentHistoryRead([.. read.Select(EntryOf)], total);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or FormatException or DbException)
        {
            throw new AgentHistoryUnreadableException(error);
        }
    }

    private static string LineOf(AgentHistoryEntry entry)
    {
        var (((operation, target), (right, outcome)), at) = entry;
        return JsonSerializer.Serialize(
            new AgentCallLine(StoreFiles.InstantText(at), operation, AgentOutcomes.TextOf(outcome), target, right is { } used ? PersonalTokenPermissions.TextOf(used) : null),
            AgentCallLineJson.Default.AgentCallLine);
    }

    private static AgentHistoryEntry EntryOf(string line) =>
        JsonSerializer.Deserialize(line, AgentCallLineJson.Default.AgentCallLine) is { At: { } at, Operation: { } operation } read && AgentOutcomes.Read(read.Outcome) is { } outcome
            ? new AgentHistoryEntry(new AgentCall(new AgentAction(operation, read.Target), new AgentResult(PersonalTokenPermissions.Read(read.Right), outcome)), StoreFiles.Instant(at))
            : throw new InvalidDataException("a call of an agent cannot be read");
}

/// <summary>A call of an agent as a line. Additions only.</summary>
internal sealed record AgentCallLine(
    string? At, string? Operation, string? Outcome,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Target = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Right = null);

/// <summary>The JSON of a line, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(AgentCallLine))]
internal sealed partial class AgentCallLineJson : JsonSerializerContext;
