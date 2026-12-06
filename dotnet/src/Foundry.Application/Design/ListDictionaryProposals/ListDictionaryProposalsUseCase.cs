using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.DictionaryProposalListViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ListDictionaryProposalsQuery"/> (E4.7): the values of the exchanges the team space keeps
/// (<c>ListObservedExchanges</c>, Traffic observation) proposed to its dictionaries (<c>RetrieveTeamDictionaries</c>), but
/// those discarded for good (<c>RetrieveDiscardedValues</c>, Team context), by <see cref="DictionaryProposals"/>. Only the
/// caller's team space is read (§11 Isolation); nothing is stored: the proposals are computed again on each call. Refused
/// with <c>DictionaryNotReadable</c> when a dictionary cannot be read.
/// </summary>
public sealed class ListDictionaryProposalsUseCase(
    ListObservedExchangesUseCase exchanges,
    RetrieveTeamDictionariesUseCase dictionaries,
    RetrieveDiscardedValuesUseCase discarded)
{
    public DictionaryProposalListViewModel Handle(ListDictionaryProposalsQuery query) =>
        new(Proposals(query.TeamSpaceId).Shown().Select(View).ToValueList(), DictionaryProposals.Threshold);

    /// <summary>
    /// The proposal of this value of this field; refused with <see cref="ObservedValueNotFoundException"/> when the team
    /// space does not propose it, a value out of bounds or of another team space included.
    /// </summary>
    public ProposedValue Proposed(TeamSpaceId teamSpaceId, string field, string value)
    {
        var named = TrafficValue.Named(field, value);
        var proposal = named is null ? null : Proposals(teamSpaceId).Proposal(named);
        return proposal is null ? throw new ObservedValueNotFoundException(field, value) : View(proposal);
    }

    private DictionaryProposals Proposals(TeamSpaceId teamSpaceId) =>
        DictionaryProposals.Of(
            exchanges.List(teamSpaceId).Select(exchange => new ExchangeBodies(exchange.RequestBody, exchange.ResponseBody)),
            Targets(teamSpaceId));

    /// <summary>Where Team context tells the team's dictionaries and its discards.</summary>
    private ProposalTargets Targets(TeamSpaceId teamSpaceId) =>
        new(
            dictionaries.Retrieve(teamSpaceId).Select(dictionary => new DictionaryFile(dictionary.Name, dictionary.Field, dictionary.Values)),
            discarded.Retrieve(teamSpaceId).Select(value => TrafficValue.Named(value.Field, value.Value)).OfType<TrafficValue>());

    private static ProposedValue View(DictionaryProposal proposal) =>
        new(proposal.Value.Field, proposal.Value.Value, proposal.Observations, proposal.Dictionary);
}
