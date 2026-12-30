using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// The exchange log kept in the replica's memory, one log per team space (§11 Isolation), never written to disk nor to a
/// repository (§11 Données). What a reception costs is counted in characters: those of its exchanges (method, path,
/// query, header names and values, bodies, service, version, host and trace id) plus <see cref="ExchangeOverhead"/> for each
/// exchange, the objects that hold it, so that many tiny exchanges cost what they weigh. Each team space keeps at most
/// <c>receptions</c> receptions and <c>characters</c> characters, and all team spaces together at most
/// <c>allCharacters</c>, the oldest reception forgotten first, of the team space then of the replica, so that no
/// Collector, nor all of them, can exhaust the replica's memory (§11 Innocuité). The last reception is kept even alone
/// over the bound: the receiver already bounds one export. Safe for the receiver's threads (one lock).
/// </summary>
internal sealed class InMemoryExchangeLog(int receptions, long characters, long allCharacters) : IExchangeLog
{
    /// <summary>The characters an exchange costs beyond its text: the objects holding it.</summary>
    internal const long ExchangeOverhead = 512;

    private readonly Teams teams = new();
    private readonly Bounds bounds = new(receptions, characters, allCharacters);

    public void Append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic) =>
        teams.Append(teamSpaceId, new Kept(traffic, Characters(traffic)), bounds);

    public TrafficHistory History(TeamSpaceId teamSpaceId)
    {
        var kept = teams.Receptions(teamSpaceId);
        return kept.Count == 0 ? TrafficHistory.Empty() : new TrafficHistory(kept);
    }

    public DateTimeOffset? CompleteSince(TeamSpaceId teamSpaceId) => teams.CompleteSince(teamSpaceId);

    public void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept) => teams.ForgetBefore(teamSpaceId, oldestKept);

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => teams.TeamSpaces();

    /// <summary>Pure: the log lives in memory, the sync member is the whole of its work, nothing is awaited.</summary>
    public ValueTask AppendAsync(TeamSpaceId teamSpaceId, ReceivedTraffic traffic, CancellationToken cancellationToken)
    {
        Append(teamSpaceId, traffic);
        return ValueTask.CompletedTask;
    }

    /// <summary>Pure: the log lives in memory, nothing is awaited.</summary>
    public ValueTask<TrafficHistory> HistoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(History(teamSpaceId));

    /// <summary>Pure: the log lives in memory, nothing is awaited.</summary>
    public ValueTask<DateTimeOffset?> CompleteSinceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(CompleteSince(teamSpaceId));

    /// <summary>Pure: the log lives in memory, nothing is awaited.</summary>
    public ValueTask ForgetBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        ForgetBefore(teamSpaceId, oldestKept);
        return ValueTask.CompletedTask;
    }

    /// <summary>Pure: the log lives in memory, nothing is awaited.</summary>
    public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(TeamSpaces());

    /// <summary>The characters one reception costs, what its bounds count.</summary>
    internal static long Characters(ReceivedTraffic traffic) => traffic.Reception.Exchanges.All.Sum(Characters);

    private static long Characters(Exchange exchange) =>
        ExchangeOverhead + exchange.Request.Line.Method.Value.Length
        + exchange.Request.Line.Target.Path.Length
        + (exchange.Request.Line.Target.Query?.Length ?? 0)
        + Characters(exchange.Request.Message) + Characters(exchange.Response.Message)
        + (exchange.Flow.Service?.Value.Length ?? 0)
        + (exchange.Flow.Version?.Value.Length ?? 0)
        + (exchange.Flow.Host?.Value.Length ?? 0)
        + (exchange.Trace?.Value.Length ?? 0)
        + (exchange.Caller?.Value.Length ?? 0);

    private static long Characters(HttpMessage message) =>
        message.Headers.Values.Sum(header => (long)header.Key.Length + header.Value.Length)
        + (message.Body?.Content.Length ?? 0);

    private sealed record Bounds(int Receptions, long Characters, long AllCharacters);

    /// <summary>One reception kept and what it costs; equal only to itself.</summary>
    private sealed class Kept(ReceivedTraffic traffic, long characters)
    {
        public ReceivedTraffic Traffic { get; } = traffic;

        public long Characters { get; } = characters;
    }

    /// <summary>The logs of every team space and the characters they cost together.</summary>
    private sealed class Teams
    {
        private readonly Lock gate = new();
        private readonly Dictionary<TeamSpaceId, TeamLog> logs = [];
        private long characters;

        public void Append(TeamSpaceId teamSpaceId, Kept entry, Bounds bounds)
        {
            lock (gate)
            {
                if (!logs.TryGetValue(teamSpaceId, out var log))
                {
                    log = new TeamLog();
                    logs[teamSpaceId] = log;
                }

                characters += entry.Characters - log.Appended(entry, bounds);
                while (characters > bounds.AllCharacters)
                {
                    var oldest = OldestBut(entry);
                    if (oldest is null)
                    {
                        return;
                    }

                    characters -= logs[oldest].ForgetOldest();
                    RemoveEmpty();
                }
            }
        }

        public IReadOnlyList<ReceivedTraffic> Receptions(TeamSpaceId teamSpaceId)
        {
            lock (gate)
            {
                return logs.TryGetValue(teamSpaceId, out var log) ? log.Receptions() : [];
            }
        }

        public DateTimeOffset? CompleteSince(TeamSpaceId teamSpaceId)
        {
            lock (gate)
            {
                return logs.TryGetValue(teamSpaceId, out var log) ? log.CompleteSince() : null;
            }
        }

        public void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept)
        {
            lock (gate)
            {
                if (!logs.TryGetValue(teamSpaceId, out var log))
                {
                    return;
                }

                characters -= log.Forgotten(oldestKept);
                RemoveEmpty();
            }
        }

        public HashSet<TeamSpaceId> TeamSpaces()
        {
            lock (gate)
            {
                return logs.Keys.ToHashSet();
            }
        }

        /// <summary>The team space whose oldest reception is the oldest of all, but the one just kept.</summary>
        private TeamSpaceId? OldestBut(Kept justKept) =>
            logs.Where(team => !ReferenceEquals(team.Value.Oldest(), justKept))
                .OrderBy(team => team.Value.Oldest()!.Traffic.ReceivedAt)
                .Select(team => team.Key)
                .FirstOrDefault();

        private void RemoveEmpty()
        {
            foreach (var empty in logs.Where(team => team.Value.IsEmpty).Select(team => team.Key).ToList())
            {
                logs.Remove(empty);
            }
        }
    }

    private sealed class TeamLog
    {
        private readonly LinkedList<Kept> kept = new();
        private long characters;
        private DateTimeOffset? first;
        private bool cut;

        public bool IsEmpty => kept.Count == 0;

        /// <summary>Keeps the entry within the team space's bounds; answers the characters forgotten.</summary>
        public long Appended(Kept entry, Bounds bounds)
        {
            first ??= entry.Traffic.ReceivedAt;
            kept.AddLast(entry);
            characters += entry.Characters;
            long forgotten = 0;
            while (kept.Count > 1 && (kept.Count > bounds.Receptions || characters > bounds.Characters))
            {
                forgotten += ForgetOldest();
            }

            return forgotten;
        }

        public long ForgetOldest()
        {
            cut = true;
            var forgotten = kept.First!.Value.Characters;
            kept.RemoveFirst();
            characters -= forgotten;
            return forgotten;
        }

        /// <summary>Forgets the receptions before <paramref name="oldestKept"/>; answers the characters forgotten.</summary>
        public long Forgotten(DateTimeOffset oldestKept)
        {
            var before = characters;
            foreach (var old in kept.Where(entry => entry.Traffic.ReceivedAt < oldestKept).ToList())
            {
                kept.Remove(old);
            }

            characters = kept.Sum(entry => entry.Characters);
            return before - characters;
        }

        /// <summary>
        /// Its first reception, or the oldest it keeps once a bound made it forget one: what it keeps is complete since then.
        /// </summary>
        public DateTimeOffset? CompleteSince() => cut ? kept.First?.Value.Traffic.ReceivedAt : first;

        public Kept? Oldest() => kept.First?.Value;

        public IReadOnlyList<ReceivedTraffic> Receptions() => [.. kept.Select(entry => entry.Traffic)];
    }
}
