using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="DiscardObservedValueCommand"/> (E4.7): only a value the team space's traffic proposes is discarded,
/// through Team context (<c>LearnedValueDiscarded</c>, beside the discards of the team memory), after which it is never
/// proposed again; any other, another team space's included, is refused with <c>ObservedValueNotFound</c> and nothing is
/// journaled (§11 Isolation). It reads the same ports as <see cref="ListDictionaryProposalsUseCase"/> and builds the same
/// <see cref="DictionaryProposals"/>: no use case calls another.
/// </summary>
public sealed class DiscardObservedValueUseCase(IObservedExchanges exchanges, ITeamDictionaries dictionaries, ITeamValueDiscards discards)
{
    public void Handle(DiscardObservedValueCommand command)
    {
        var proposal = Proposal(command) ?? throw new ObservedValueNotFoundException(command.Field, command.Value);
        discards.Discard(new DiscardTeamValueCommand(command.TeamSpaceId, proposal.Value.Field, proposal.Value.Value, command.Author));
    }

    private DictionaryProposal? Proposal(DiscardObservedValueCommand command) =>
        TrafficValue.Named(command.Field, command.Value) is { } named ? Proposals(command.TeamSpaceId).Proposal(named) : null;

    private DictionaryProposals Proposals(TeamSpaceId teamSpaceId)
    {
        var bodies = exchanges.List(teamSpaceId).Select(exchange => new ExchangeBodies(exchange.RequestBody, exchange.ResponseBody));
        var targets = new ProposalTargets(
            dictionaries.Of(teamSpaceId).Select(dictionary => new DictionaryFile(dictionary.Name, dictionary.Field, dictionary.Values)),
            discards.Discarded(teamSpaceId).Select(value => TrafficValue.Named(value.Field, value.Value)).OfType<TrafficValue>());
        return DictionaryProposals.Of(bodies, targets);
    }
}
