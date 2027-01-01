using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Messages;

namespace Foundry.Infrastructure.Messages;

/// <summary>
/// The words of the pull request of an evolution an agent proposed (FR-204, E1.21), from the message files of its language (<c>pr.evolution.*</c>): who
/// proposes it, why, who accepted it, and the compatibility of the contract once changed (E1.14). A text of another team is written as code, on one line:
/// it notifies nobody and links to nothing on the forge.
/// </summary>
internal sealed class MessagesContractEvolutionWording : IContractEvolutionWording
{
    public string Title(Language language, EvolutionSubject subject) => string.Empty;

    public string Body(Language language, EvolutionFile evolution, Reviewer accepted, ProposedCompatibility compatibility) => string.Empty;
}
