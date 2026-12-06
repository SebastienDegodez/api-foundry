using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.AiProviderAdministration;

/// <summary>
/// The usage the administrator reads (§11 Audit, story #57 AC-03): the journals of every team space, only the calls since
/// the period's start, counted by provider and the latest listed newest first, at most fifty, whatever the journals hold; a
/// journal that cannot be read is named, the others still read. Port of ListAiUsageHandlerTest.java.
/// </summary>
public sealed class ListAiUsageTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AiProvider Openai = new("openai");
    private static readonly DateTimeOffset Since = DateTimeOffset.Parse("2026-11-04T09:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    private readonly Journal journal = new();

    [Fact]
    public void CountsTheCallsOfEverySpaceSinceTheStartByProviderAndListsTheLatestFirst()
    {
        journal.Keep(Payments, Since.AddSeconds(-1), Openai);
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since.AddSeconds(60), Copilot);
        journal.Keep(Payments, Since.AddSeconds(120), Openai);

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([new ProviderCalls(Openai, 2), new ProviderCalls(Copilot, 1)], usage.Providers);
        Assert.Equal([Since.AddSeconds(120), Since.AddSeconds(60), Since], usage.Latest.Select(entry => entry.At).ToList());
        Assert.Equal([Payments, Claims, Payments], usage.Latest.Select(entry => entry.TeamSpaceId).ToList());
    }

    [Fact]
    public void ProvidersFirstCalledAtOnceAreListedByName()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since, Copilot);

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([new ProviderCalls(Copilot, 1), new ProviderCalls(Openai, 1)], usage.Providers);
    }

    [Fact]
    public void ListsAtMostFiftyCallsButCountsThemAll()
    {
        foreach (var minute in Enumerable.Range(0, 60))
        {
            journal.Keep(Payments, Since.AddSeconds(60L * minute), Openai);
        }

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal(50, usage.Latest.Count);
        Assert.Equal(Since.AddSeconds(60L * 59), usage.Latest[0].At);
        Assert.Equal([new ProviderCalls(Openai, 60)], usage.Providers);
    }

    [Fact]
    public void ReadsEveryCallOfAHugeJournalButHoldsOnlyTheLatestFiftyAndTheCounts()
    {
        var usage = new ListAiUsageUseCase(new Endless(200_000)).List(new ListAiUsageQuery(Since));

        Assert.Equal([new ProviderCalls(Openai, 100_000), new ProviderCalls(Copilot, 100_000)], usage.Providers);
        Assert.Equal(ListAiUsageUseCase.Latest, usage.Latest.Count);
        Assert.Equal(Since.AddSeconds(199_999), usage.Latest[0].At);
        Assert.Equal(Since.AddSeconds(199_950), usage.Latest[49].At);
    }

    [Fact]
    public void AsksEachJournalOnlyForTheCallsSinceTheStart()
    {
        journal.Keep(Payments, Since.AddSeconds(-1), Openai);

        new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([Since], journal.Asked);
    }

    [Fact]
    public void CountsNoCallOfAJournalReadOnlyInPart()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since.AddSeconds(60), Copilot);
        journal.Unreadable.Add(Claims);

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([Payments], usage.Latest.Select(entry => entry.TeamSpaceId).ToList());
        Assert.Equal([new ProviderCalls(Openai, 1)], usage.Providers);
    }

    [Fact]
    public void JournalsThatCannotBeListedGiveNoUsageAndSaySoRatherThanFail()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Unlisted = true;

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.False(usage.Listed);
        Assert.Empty(usage.Providers);
        Assert.Empty(usage.Latest);
        Assert.True(new ListAiUsageUseCase(new Journal()).List(new ListAiUsageQuery(Since)).Listed);
    }

    [Fact]
    public void NamesAJournalThatCannotBeReadAndStillReadsTheOthers()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since.AddSeconds(60), Copilot);
        journal.Unreadable.Add(Claims);

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([Claims], usage.Unreadable);
        Assert.Equal([new ProviderCalls(Openai, 1)], usage.Providers);
        Assert.Empty(new ListAiUsageUseCase(new Journal()).List(new ListAiUsageQuery(Since)).Unreadable);
    }

    [Fact]
    public void NamesAJournalThatFailsWhileBeingReadAndCountsNoneOfItsCalls()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since.AddSeconds(60), Copilot);
        journal.Failing.Add(Claims);

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([Claims], usage.Unreadable);
        Assert.Equal([new ProviderCalls(Openai, 1)], usage.Providers);
        Assert.Equal([Payments], usage.Latest.Select(entry => entry.TeamSpaceId).ToList());
    }

    [Fact]
    public void ACancelledReadStopsTheListingInsteadOfNamingTheJournalUnreadable()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Cancelled.Add(Payments);

        Assert.Throws<OperationCanceledException>(() => new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since)));
    }

    [Fact]
    public void AProvidersFirstCallIsTheEarliestEvenWhenTheJournalIsNotInOrder()
    {
        journal.Keep(Payments, Since.AddSeconds(120), Openai);
        journal.Keep(Payments, Since.AddSeconds(60), Copilot);
        journal.Keep(Payments, Since, Openai);

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([new ProviderCalls(Openai, 2), new ProviderCalls(Copilot, 1)], usage.Providers);
    }

    [Theory]
    [InlineData(0, 90)]
    [InlineData(90, 0)]
    public void AProviderOfTwoSpacesIsCountedOnceWithTheEarliestOfTheirFirstCalls(int paymentsAt, int claimsAt)
    {
        journal.Keep(Payments, Since.AddSeconds(paymentsAt), Openai);
        journal.Keep(Claims, Since.AddSeconds(claimsAt), Openai);
        journal.Keep(Claims, Since.AddSeconds(45), Copilot);

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal([new ProviderCalls(Openai, 2), new ProviderCalls(Copilot, 1)], usage.Providers);
    }

    // Not in the Java test: the ties of the Java heap. 60 calls of the same time: java.util.PriorityQueue (a binary heap)
    // keeps the 50 latest and lists them 59, 1, 2, ... 49 (measured on the JDK); a 4-ary heap would not.
    [Fact]
    public void CallsOfTheSameTimeAreKeptAndListedAsTheJavaHeapDoes()
    {
        foreach (var call in Enumerable.Range(0, 60))
        {
            journal.Keep(Payments, Since, Openai, "call " + call);
        }

        var usage = new ListAiUsageUseCase(journal).List(new ListAiUsageQuery(Since));

        Assert.Equal(
            ["call 59", .. Enumerable.Range(1, 49).Select(call => "call " + call)],
            usage.Latest.Select(entry => entry.Call.Input).ToList());
    }

    private static AiCallEntry Entry(TeamSpaceId teamSpaceId, DateTimeOffset at, AiProvider provider, string input = "POST /pastry request.body.price (price)") =>
        new(teamSpaceId, at, new AiCalled(provider, "model", "gap-filling", input, new AiScore(1, 1)));

    /// <summary>
    /// One team space whose journal gives this many calls, one second apart, alternating providers, made one at a time and
    /// held nowhere.
    /// </summary>
    private sealed record Endless(int Calls) : IAiUsageJournalGateway
    {
        public bool Record(TeamSpaceId teamSpaceId, AiCalled call) => throw new NotSupportedException("read only");

        public bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader)
        {
            foreach (var second in Enumerable.Range(0, Calls))
            {
                reader(Entry(teamSpaceId, Since.AddSeconds(second), second % 2 == 0 ? Openai : Copilot));
            }

            return true;
        }

        public IReadOnlyList<TeamSpaceId> TeamSpaces() => [Payments];
    }

    /// <summary>A journal holding the calls the test keeps, per team space.</summary>
    private sealed class Journal : IAiUsageJournalGateway
    {
        private readonly Dictionary<TeamSpaceId, List<AiCallEntry>> calls = [];

        public List<DateTimeOffset> Asked { get; } = [];

        public HashSet<TeamSpaceId> Unreadable { get; } = [];

        public HashSet<TeamSpaceId> Failing { get; } = [];

        public HashSet<TeamSpaceId> Cancelled { get; } = [];

        public bool Unlisted { get; set; }

        public void Keep(TeamSpaceId teamSpaceId, DateTimeOffset at, AiProvider provider, string input = "POST /pastry request.body.price (price)")
        {
            if (!calls.TryGetValue(teamSpaceId, out var entries))
            {
                entries = calls[teamSpaceId] = [];
            }

            entries.Add(Entry(teamSpaceId, at, provider, input));
        }

        public bool Record(TeamSpaceId teamSpaceId, AiCalled call) => throw new NotSupportedException("read only");

        public bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader)
        {
            Asked.Add(since);
            if (Cancelled.Contains(teamSpaceId))
            {
                throw new OperationCanceledException();
            }

            if (Failing.Contains(teamSpaceId))
            {
                throw new InvalidOperationException("the journal cannot be read");
            }

            foreach (var entry in calls.GetValueOrDefault(teamSpaceId) ?? [])
            {
                if (entry.At >= since)
                {
                    reader(entry);
                }
            }

            return !Unreadable.Contains(teamSpaceId);
        }

        public IReadOnlyList<TeamSpaceId> TeamSpaces() =>
            Unlisted ? throw new InvalidOperationException("the journals cannot be listed") : [.. calls.Keys];
    }
}
