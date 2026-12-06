using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.DictionaryProposalListViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Lists the values of the exchanges the team space keeps (Traffic observation) proposed to its dictionaries (Team context),
/// but those discarded for good, by <see cref="DictionaryProposals"/> (E4.7). Only the caller's team space is read (§11
/// Isolation); nothing is stored: the proposals are computed again on each call. Refused with <c>DictionaryNotReadable</c>
/// when a dictionary cannot be read.
/// </summary>
public sealed class ListDictionaryProposalsUseCase(
    ListObservedExchangesUseCase exchanges,
    RetrieveTeamDictionariesUseCase dictionaries,
    RetrieveDiscardedValuesUseCase discarded)
{
    public DictionaryProposalListViewModel List(TeamSpaceId teamSpaceId) =>
        new(Proposals(teamSpaceId).Shown().Select(View).ToValueList(), DictionaryProposals.Threshold);

    /// <summary>
    /// The proposal of this value of this field; refused with <see cref="ObservedValueNotFoundException"/> when the team
    /// space does not propose it, a value out of bounds or of another team space included.
    /// </summary>
    public ProposedTrafficValue Proposed(TeamSpaceId teamSpaceId, string? field, string? value) =>
        TrafficValue.Named(field, value) is { } named && Proposals(teamSpaceId).Proposal(named) is { } proposal
            ? View(proposal)
            : throw new ObservedValueNotFoundException(field ?? "null", value ?? "null");

    private DictionaryProposals Proposals(TeamSpaceId teamSpaceId)
    {
        var bodies = exchanges.List(teamSpaceId).Select(exchange => new ExchangeBodies(exchange.RequestBody, exchange.ResponseBody));
        var targets = new ProposalTargets(
            dictionaries.Retrieve(teamSpaceId).Select(dictionary => new DictionaryFile(dictionary.Name, dictionary.Field, dictionary.Values)),
            discarded.Retrieve(teamSpaceId).Select(value => TrafficValue.Named(value.Field, value.Value)).OfType<TrafficValue>());
        return DictionaryProposals.Of(bodies, targets);
    }

    private static ProposedTrafficValue View(DictionaryProposal proposal) =>
        new(proposal.Value.Field, proposal.Value.Value, proposal.Observations, proposal.Dictionary);
}
