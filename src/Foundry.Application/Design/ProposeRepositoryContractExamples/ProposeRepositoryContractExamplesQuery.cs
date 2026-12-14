using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Query: the draft proposal of the examples of the contract a repository branch holds (E1.1), with these techniques, for
/// the proposal of this identifier.
/// </summary>
public sealed record ProposeRepositoryContractExamplesQuery(
    string ProposalId,
    TeamSpaceId TeamSpaceId,
    ContractLocation Location,
    ValueList<Technique> Techniques,
    AiRegeneration AiRegeneration)
{
    /// <summary>The written AI outputs taken again (E1.7).</summary>
    public ProposeRepositoryContractExamplesQuery(string proposalId, TeamSpaceId teamSpaceId, ContractLocation location, ValueList<Technique> techniques)
        : this(proposalId, teamSpaceId, location, techniques, AiRegeneration.NotRequested)
    {
    }
}
