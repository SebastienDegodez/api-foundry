using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port of the words of the pull request of an evolution an agent proposed and a person accepted (FR-204, E1.21), in a language.</summary>
public interface IContractEvolutionWording
{
    string Title(Language language, EvolutionSubject subject);

    /// <summary>Who proposes it and why, who accepted it, then the compatibility of the contract once changed (E1.14).</summary>
    string Body(Language language, EvolutionFile evolution, Reviewer accepted, ProposedCompatibility compatibility);
}
