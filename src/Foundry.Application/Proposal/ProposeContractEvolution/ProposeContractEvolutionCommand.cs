using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: an agent proposes an evolution of the contract of an API to the team that owns it (FR-204).</summary>
public sealed record ProposeContractEvolutionCommand(EvolutionAuthor Author, ApiName Api, EvolutionRequest Request)
{
    /// <summary>The identifier the evolution takes: the same proposal sent again has the same one.</summary>
    public EvolutionId Id { get; } = EvolutionId.Of(Author, Api, Request);
}
