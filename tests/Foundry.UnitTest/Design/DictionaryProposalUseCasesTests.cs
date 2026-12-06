using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ScenarioWorkflows;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The values of a team space's traffic proposed to its dictionaries, and their discard for good (E4.7): computed from the
/// exchanges it keeps and its own dictionaries, a discarded value never proposed again; a value it does not propose, another
/// team space's included, is <see cref="ObservedValueNotFoundException"/> and nothing is journaled (§11 Isolation). Port of
/// ListDictionaryProposalsHandler and DiscardObservedValueHandler.
/// </summary>
public sealed class DictionaryProposalUseCasesTests
{
    private static readonly TeamSpaceId Values = new("values-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly PaymentsTraffic traffic = new();
    private readonly InMemoryTeamFolder folder = new();
    private readonly Journal journal = new();
    private readonly ListDictionaryProposalsUseCase proposals;
    private readonly DiscardObservedValueUseCase discard;

    public DictionaryProposalUseCasesTests()
    {
        folder.AddDictionary(Values, "order-status.csv", "status", ["PENDING", "PAID"]);
        folder.OpenSpace(Claims);
        traffic.Answered(Values, "GET /orders/1", 200, 3, new Dictionary<string, string>(), """{"order":{"status":"SHIPPED"}}""");
        traffic.Answered(Values, "GET /orders/2", 200, 2, new Dictionary<string, string>(), """{"order":{"status":"DELAYED"}}""");
        proposals = new ListDictionaryProposalsUseCase(new ListObservedExchangesUseCase(traffic, traffic, traffic),
            new RetrieveTeamDictionariesUseCase(folder), new RetrieveDiscardedValuesUseCase(journal));
        discard = new DiscardObservedValueUseCase(proposals, new DiscardTeamValueUseCase(journal));
    }

    [Fact]
    public void Proposes_the_values_observed_at_least_twice_the_most_observed_first()
    {
        Assert.Equal(new DictionaryProposalListViewModel(new ValueList<DictionaryProposalListViewModel.ProposedTrafficValue>(
            [new("order.status", "SHIPPED", 3, "order-status.csv"), new("order.status", "DELAYED", 2, "order-status.csv")]), 2), proposals.List(Values));
        Assert.Empty(proposals.List(Claims).Proposed);
    }

    [Fact]
    public void A_discarded_value_is_journaled_and_never_proposed_nor_discarded_again()
    {
        discard.Handle(new DiscardObservedValueCommand(Values, "order.status", "DELAYED", "claire"));

        Assert.Equal(["SHIPPED"], proposals.List(Values).Proposed.Select(value => value.Value));
        Assert.Single(journal.Memory(Values).Discarded());
        Assert.Throws<ObservedValueNotFoundException>(() => discard.Handle(new DiscardObservedValueCommand(Values, "order.status", "DELAYED", "claire")));
    }

    [Fact]
    public void A_value_another_team_space_or_nobody_proposes_is_not_found_and_nothing_is_journaled()
    {
        Assert.Throws<ObservedValueNotFoundException>(() => discard.Handle(new DiscardObservedValueCommand(Claims, "order.status", "SHIPPED", "karim")));
        var unnamed = Assert.Throws<ObservedValueNotFoundException>(() => proposals.Proposed(Values, null, null));
        Assert.Equal(((string?)null, (string?)null), (unnamed.Field, unnamed.Value));
        var refusal = Assert.Throws<ObservedValueNotFoundException>(() => proposals.Proposed(Values, "order status", "SHIPPED"));
        Assert.Equal(("order status", "SHIPPED"), (refusal.Field, refusal.Value));
        Assert.Empty(journal.Memory(Claims).Discarded());
        Assert.Empty(journal.Memory(Values).Discarded());
    }

    [Fact]
    public void Discarding_a_value_out_of_the_bounds_of_the_memory_is_refused()
    {
        var learned = new DiscardTeamValueUseCase(journal);

        Assert.Throws<LearnedValueNotFoundException>(() => learned.Handle(new DiscardTeamValueCommand(Values, "", "SHIPPED", "claire")));
    }

    private sealed class Journal : IMemoryJournalGateway
    {
        private readonly List<(TeamSpaceId TeamSpace, MemoryEntry Entry)> entries = [];

        public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author) => entries.Add((teamSpaceId, entry));

        public TeamMemory Memory(TeamSpaceId teamSpaceId) =>
            new(new ValueList<MemoryEntry>(entries.Where(entry => entry.TeamSpace == teamSpaceId).Select(entry => entry.Entry)));
    }
}
