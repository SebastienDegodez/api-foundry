using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Command: propose the examples of the contract a repository branch holds (E1.1), with these techniques, as the proposal
/// of this identifier.
/// </summary>
public sealed record ProposeRepositoryContractExamplesCommand(
    string ProposalId,
    TeamSpaceId TeamSpaceId,
    ContractLocation Location,
    ValueList<Technique> Techniques,
    AiRegeneration AiRegeneration)
{
    /// <summary>The written AI outputs taken again (E1.7).</summary>
    public ProposeRepositoryContractExamplesCommand(string proposalId, TeamSpaceId teamSpaceId, ContractLocation location, ValueList<Technique> techniques)
        : this(proposalId, teamSpaceId, location, techniques, AiRegeneration.NotRequested)
    {
    }
}
