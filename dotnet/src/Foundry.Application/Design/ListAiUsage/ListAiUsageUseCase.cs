using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Lists the AI usage (§11 Audit, §11 Isolation): the journal of each team space read apart, one call at a time, and only
/// its calls since the query's time; they are counted by provider, in the order of each provider's first call, and only the
/// <see cref="Latest"/> latest are held, listed newest first. Whatever the journals hold, the reading keeps no more than
/// these counts and these calls. A journal that cannot be read whole is named unreadable and none of its calls counts; the
/// others are still read. Journals that cannot be listed give no usage, said so, never an error.
/// </summary>
public sealed class ListAiUsageUseCase(IAiUsageJournalGateway journal)
{
    internal const int Latest = 50;

    private static readonly IComparer<AiCallEntry> OldestFirst = Comparer<AiCallEntry>.Create((left, right) => left.At.CompareTo(right.At));

    public AiUsageViewModel List(ListAiUsageQuery query)
    {
        IReadOnlyList<TeamSpaceId> spaces;
        try
        {
            spaces = journal.TeamSpaces();
        }
        catch (Exception unlisted) when (unlisted is not OperationCanceledException and not OutOfMemoryException)
        {
            return AiUsageViewModel.Unlisted();
        }

        var tally = new Tally();
        List<TeamSpaceId> unreadable = [];
        foreach (var space in spaces)
        {
            var read = new Tally();
            if (Whole(space, query, read))
            {
                tally.Add(read);
            }
            else
            {
                unreadable.Add(space);
            }
        }

        return new AiUsageViewModel(tally.Providers(), tally.LatestCalls(), [.. unreadable]);
    }

    /// <summary>Whether the space's journal was read whole into this tally.</summary>
    private bool Whole(TeamSpaceId space, ListAiUsageQuery query, Tally read)
    {
        try
        {
            return journal.Read(space, query.Since, read.Count);
        }
        catch (Exception unread) when (unread is not OperationCanceledException and not OutOfMemoryException)
        {
            return false;
        }
    }

    /// <summary>The calls read so far: a count and a first call per provider, the latest.</summary>
    private sealed class Tally
    {
        private readonly Dictionary<AiProvider, CallCount> counts = [];
        private readonly JavaPriorityQueue<AiCallEntry> latest = new(OldestFirst);

        public void Count(AiCallEntry entry)
        {
            if (!counts.TryGetValue(entry.Call.Provider, out var count))
            {
                count = counts[entry.Call.Provider] = new CallCount(entry.At);
            }

            count.Add(entry.At);
            Keep(entry);
        }

        /// <summary>The calls of another tally, a journal read whole, counted here too.</summary>
        public void Add(Tally read)
        {
            foreach (var (provider, count) in read.counts)
            {
                counts[provider] = counts.TryGetValue(provider, out var known) ? known.Plus(count) : count;
            }

            foreach (var entry in read.latest.Items)
            {
                Keep(entry);
            }
        }

        public ValueList<ProviderCalls> Providers() =>
            [.. counts.OrderBy(count => count.Value.First).ThenBy(count => count.Key.Identifier, StringComparer.Ordinal)
                .Select(count => new ProviderCalls(count.Key, count.Value.Calls))];

        public ValueList<AiCallEntry> LatestCalls() => [.. latest.Items.OrderByDescending(entry => entry.At)];

        private void Keep(AiCallEntry entry)
        {
            latest.Offer(entry);
            if (latest.Count > Latest)
            {
                latest.Poll();
            }
        }
    }

    /// <summary>The calls of one provider and the time of its first.</summary>
    private sealed class CallCount(DateTimeOffset first, long calls)
    {
        public CallCount(DateTimeOffset first)
            : this(first, 0)
        {
        }

        public DateTimeOffset First { get; private set; } = first;

        public long Calls { get; private set; } = calls;

        public CallCount Plus(CallCount other) => new(other.First < First ? other.First : First, Calls + other.Calls);

        public void Add(DateTimeOffset at)
        {
            Calls++;
            if (at < First)
            {
                First = at;
            }
        }
    }
}
