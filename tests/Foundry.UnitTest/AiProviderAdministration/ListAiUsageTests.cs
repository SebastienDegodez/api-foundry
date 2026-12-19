using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.AiProviderAdministration;

/// <summary>
/// The usage the administrator reads (§11 Audit, story #57 AC-03): the journals of every team space, only the calls since
/// the period's start, counted by provider and the latest listed newest first, at most fifty, whatever the journals hold; a
/// journal that cannot be read is named, the others still read.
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
    public async Task CountsTheCallsOfEverySpaceSinceTheStartByProviderAndListsTheLatestFirst()
    {
        journal.Keep(Payments, Since.AddSeconds(-1), Openai);
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since.AddSeconds(60), Copilot);
        journal.Keep(Payments, Since.AddSeconds(120), Openai);

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.Equal([new ProviderCalls(Openai, 2), new ProviderCalls(Copilot, 1)], usage.Providers);
        Assert.Equal([Since.AddSeconds(120), Since.AddSeconds(60), Since], usage.Latest.Select(entry => entry.At).ToList());
        Assert.Equal([Payments, Claims, Payments], usage.Latest.Select(entry => entry.TeamSpaceId).ToList());
    }

    [Fact]
    public async Task ListsAtMostFiftyCallsButCountsThemAll()
    {
        foreach (var minute in Enumerable.Range(0, 60))
        {
            journal.Keep(Payments, Since.AddSeconds(60L * minute), Openai);
        }

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.Equal(50, usage.Latest.Count);
        Assert.Equal(Since.AddSeconds(60L * 59), usage.Latest[0].At);
        Assert.Equal([new ProviderCalls(Openai, 60)], usage.Providers);
    }

    [Fact]
    public async Task ReadsEveryCallOfAHugeJournalButHoldsOnlyTheLatestFiftyAndTheCounts()
    {
        var usage = await new ListAiUsageUseCase(new Endless(200_000), SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.Equal([new ProviderCalls(Openai, 100_000), new ProviderCalls(Copilot, 100_000)], usage.Providers);
        Assert.Equal(ListAiUsageUseCase.Latest, usage.Latest.Count);
        Assert.Equal(Since.AddSeconds(199_999), usage.Latest[0].At);
        Assert.Equal(Since.AddSeconds(199_950), usage.Latest[49].At);
    }

    [Fact]
    public async Task JournalsThatCannotBeListedGiveNoUsageAndSaySoRatherThanFail()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Unlisted = true;

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.False(usage.Listed);
        Assert.Empty(usage.Providers);
        Assert.Empty(usage.Latest);
        Assert.True((await new ListAiUsageUseCase(new Journal(), SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken)).Listed);
    }

    [Fact]
    public async Task NamesAJournalThatCannotBeReadAndStillReadsTheOthers()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since.AddSeconds(60), Copilot);
        journal.Unreadable.Add(Claims);

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.Equal([Claims], usage.Unreadable);
        Assert.Equal([new ProviderCalls(Openai, 1)], usage.Providers);
        Assert.Empty((await new ListAiUsageUseCase(new Journal(), SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken)).Unreadable);
    }

    [Fact]
    public async Task NamesAJournalThatFailsWhileBeingReadAndCountsNoneOfItsCalls()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Keep(Claims, Since.AddSeconds(60), Copilot);
        journal.Failing.Add(Claims);

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.Equal([Claims], usage.Unreadable);
        Assert.Equal([new ProviderCalls(Openai, 1)], usage.Providers);
        Assert.Equal([Payments], usage.Latest.Select(entry => entry.TeamSpaceId).ToList());
    }

    [Fact]
    public async Task ACancelledReadStopsTheListingInsteadOfNamingTheJournalUnreadable()
    {
        journal.Keep(Payments, Since, Openai);
        journal.Cancelled.Add(Payments);

        await Assert.ThrowsAsync<OperationCanceledException>(async () => await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AProvidersFirstCallIsTheEarliestEvenWhenTheJournalIsNotInOrder()
    {
        journal.Keep(Payments, Since.AddSeconds(120), Openai);
        journal.Keep(Payments, Since.AddSeconds(60), Copilot);
        journal.Keep(Payments, Since, Openai);

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.Equal([new ProviderCalls(Openai, 2), new ProviderCalls(Copilot, 1)], usage.Providers);
    }

    [Theory]
    [InlineData(0, 90)]
    [InlineData(90, 0)]
    public async Task AProviderOfTwoSpacesIsCountedOnceWithTheEarliestOfTheirFirstCalls(int paymentsAt, int claimsAt)
    {
        journal.Keep(Payments, Since.AddSeconds(paymentsAt), Openai);
        journal.Keep(Claims, Since.AddSeconds(claimsAt), Openai);
        journal.Keep(Claims, Since.AddSeconds(45), Copilot);

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

        Assert.Equal([new ProviderCalls(Openai, 2), new ProviderCalls(Copilot, 1)], usage.Providers);
    }

    // Ties: 60 calls of the same time. A binary heap keeps the 50 latest and lists them 59, 1, 2, ... 49; a 4-ary heap
    // would not.
    [Fact]
    public async Task CallsOfTheSameTimeAreKeptUpToTheLatestCount()
    {
        foreach (var call in Enumerable.Range(0, 60))
        {
            journal.Keep(Payments, Since, Openai, "call " + call);
        }

        var usage = await new ListAiUsageUseCase(journal, SignedInUser.Administrator()).ListAsync(new ListAiUsageQuery(Since), TestContext.Current.CancellationToken);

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
        private bool Record(TeamSpaceId teamSpaceId, AiCalled call) => throw new NotSupportedException("read only");

        private bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader)
        {
            foreach (var second in Enumerable.Range(0, Calls))
            {
                reader(Entry(teamSpaceId, Since.AddSeconds(second), second % 2 == 0 ? Openai : Copilot));
            }

            return true;
        }

        public ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken) => ValueTask.FromResult(Record(teamSpaceId, call));

        public ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId, since, reader));

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([Payments]);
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

        private bool Record(TeamSpaceId teamSpaceId, AiCalled call) => throw new NotSupportedException("read only");

        private bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader)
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

        private IReadOnlyList<TeamSpaceId> TeamSpaces() =>
            Unlisted ? throw new InvalidOperationException("the journals cannot be listed") : [.. calls.Keys];

        public ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken) => ValueTask.FromResult(Record(teamSpaceId, call));

        public ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId, since, reader));

        public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) => ValueTask.FromResult(TeamSpaces());
    }
}
