using Foundry.UnitTest.Authorization;
using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.ScenarioWorkflows;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The values of a team space's traffic proposed to its dictionaries, and their discard for good (E4.7): computed from the
/// exchanges it keeps and its own dictionaries, a discarded value never proposed again; a value it does not propose, another
/// team space's included, is <see cref="ObservedValueNotFoundException"/> and nothing is journaled (§11 Isolation).
/// </summary>
public sealed class DictionaryProposalUseCasesTests
{
    private static readonly TeamSpaceId Values = new("values-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly PaymentsTraffic traffic = new();
    private readonly InMemoryTeamFolder folder = new();
    private readonly Journal journal = new();
    private readonly ListDictionaryProposalsUseCase proposals;

    public DictionaryProposalUseCasesTests()
    {
        folder.AddDictionary(Values, "order-status.csv", "status", ["PENDING", "PAID"]);
        folder.OpenSpace(Claims);
        traffic.Answered(Values, "GET /orders/1", 200, 3, new Dictionary<string, string>(), """{"order":{"status":"SHIPPED"}}""");
        traffic.Answered(Values, "GET /orders/2", 200, 2, new Dictionary<string, string>(), """{"order":{"status":"DELAYED"}}""");
        var exchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var dictionaries = new TeamDictionaryFiles(new TeamSpaceSettings(folder, new NoTeamAiChoices()));
        var discards = new TeamValueDiscards(new TeamSpaceDiscards(journal));
        proposals = new ListDictionaryProposalsUseCase(exchanges, dictionaries, discards, Contributor.OfTheTeam);
    }

    [Fact]
    public async Task Proposes_the_values_observed_at_least_twice_the_most_observed_first()
    {
        Assert.Equal(new DictionaryProposalListViewModel(new ValueList<DictionaryProposalListViewModel.ProposedTrafficValue>(
            [new("order.status", "SHIPPED", 3, "order-status.csv"), new("order.status", "DELAYED", 2, "order-status.csv")]), 2), (await proposals.ListAsync(Values, TestContext.Current.CancellationToken)));
        Assert.Empty((await proposals.ListAsync(Claims, TestContext.Current.CancellationToken)).Proposed);
    }

    [Fact]
    public async Task A_value_another_team_space_or_nobody_proposes_is_not_found_and_nothing_is_journaled()
    {
        await Assert.ThrowsAsync<ObservedValueNotFoundException>(async () => await proposals.ProposedAsync(Claims, "order.status", "SHIPPED", TestContext.Current.CancellationToken));
        var unnamed = await Assert.ThrowsAsync<ObservedValueNotFoundException>(async () => await proposals.ProposedAsync(Values, null, null, TestContext.Current.CancellationToken));
        Assert.Equal(((string?)null, (string?)null), (unnamed.Field, unnamed.Value));
        var refusal = await Assert.ThrowsAsync<ObservedValueNotFoundException>(async () => await proposals.ProposedAsync(Values, "order status", "SHIPPED", TestContext.Current.CancellationToken));
        Assert.Equal(("order status", "SHIPPED"), (refusal.Field, refusal.Value));
        Assert.Empty(journal.Memory(Claims).Discarded());
        Assert.Empty(journal.Memory(Values).Discarded());
    }

    [Fact]
    public async Task Discarding_a_value_out_of_the_bounds_of_the_memory_is_refused()
    {
        var learned = new DiscardTeamValueUseCase(journal, Contributor.OfTheTeam);

        await Assert.ThrowsAsync<LearnedValueNotFoundException>(() => learned.HandleAsync(new DiscardTeamValueCommand(Values, "", "SHIPPED", "claire"), TestContext.Current.CancellationToken));
    }

    private sealed class Journal : IMemoryJournalGateway
    {

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
        {
            Record(teamSpaceId, entry, author);
            return ValueTask.CompletedTask;
        }

        public ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Memory(teamSpaceId));
        private readonly List<(TeamSpaceId TeamSpace, MemoryEntry Entry)> entries = [];

        public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author) => entries.Add((teamSpaceId, entry));

        public TeamMemory Memory(TeamSpaceId teamSpaceId) =>
            new(new ValueList<MemoryEntry>(entries.Where(entry => entry.TeamSpace == teamSpaceId).Select(entry => entry.Entry)));
    }
}
