using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.DictionaryProposalListViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Lists the values of the exchanges the team space keeps (Traffic observation) proposed to its dictionaries (Team context),
/// but those discarded for good, by <see cref="DictionaryProposals"/> (E4.7). Only the caller's team space is read (§11
/// Isolation); nothing is stored: the proposals are computed again on each call. Refused with <see cref="TeamDictionaryNotReadableException"/>
/// when a dictionary cannot be read.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListDictionaryProposalsUseCase(
    IObservedExchanges exchanges,
    ITeamDictionaries dictionaries,
    ITeamValueDiscards discards,
    IUserAuthorization user)
{
    public async ValueTask<DictionaryProposalListViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return new((await ProposalsAsync(teamSpaceId, cancellationToken)).Shown().Select(View).ToValueList(), DictionaryProposals.Threshold);
    }

    /// <summary>
    /// The proposal of this value of this field; refused with <see cref="ObservedValueNotFoundException"/> when the team
    /// space does not propose it, a value out of bounds or of another team space included.
    /// </summary>
    public async ValueTask<ProposedTrafficValue> ProposedAsync(
        TeamSpaceId teamSpaceId, string? field, string? value, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return TrafficValue.Named(field, value) is { } named && (await ProposalsAsync(teamSpaceId, cancellationToken)).Proposal(named) is { } proposal
            ? View(proposal)
            : throw new ObservedValueNotFoundException(field, value);
    }

    private async ValueTask<DictionaryProposals> ProposalsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var bodies = (await exchanges.ListAsync(teamSpaceId, cancellationToken)).Select(exchange => new ExchangeBodies(exchange.RequestBody, exchange.ResponseBody));
        var targets = new ProposalTargets(
            (await dictionaries.OfAsync(teamSpaceId, cancellationToken)).Select(dictionary => new DictionaryFile(dictionary.Name, dictionary.Field, dictionary.Values)),
            (await discards.DiscardedAsync(teamSpaceId, cancellationToken)).Select(value => TrafficValue.Named(value.Field, value.Value)).OfType<TrafficValue>());
        return DictionaryProposals.Of(bodies, targets);
    }

    private static ProposedTrafficValue View(DictionaryProposal proposal) =>
        new(proposal.Value.Field, proposal.Value.Value, proposal.Observations, proposal.Dictionary);
}
