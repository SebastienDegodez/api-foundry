using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="DiscardObservedValueCommand"/> (E4.7): only a value the team space's traffic proposes is discarded,
/// through Team context's <c>DiscardTeamValue</c> (<c>LearnedValueDiscarded</c>, beside the discards of the team memory),
/// after which it is never proposed again; any other, another team space's included, is refused with
/// <see cref="ObservedValueNotFoundException"/> and nothing is journaled (§11 Isolation).
/// </summary>
public sealed class DiscardObservedValueUseCase(ListDictionaryProposalsUseCase proposals, DiscardTeamValueUseCase discard)
{
    public void Handle(DiscardObservedValueCommand command)
    {
        var proposed = proposals.Proposed(command.TeamSpaceId, command.Field, command.Value);
        discard.Handle(new DiscardTeamValueCommand(command.TeamSpaceId, proposed.Field, proposed.Value, command.Author));
    }
}
