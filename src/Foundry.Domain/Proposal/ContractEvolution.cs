using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Aggregate root: an evolution of the contract of an API that an agent proposes to the team that owns it (FR-204), in review until a person of
/// that team decides. It changes nothing by itself: neither the contract nor the repository that holds it.
/// </summary>
public sealed class ContractEvolution(EvolutionId id, EvolutionFile file)
{
    public static ContractEvolution Propose(EvolutionId id, FiledEvolution filed, EvolutionSubject subject) => new(id, new(filed, subject));

    public EvolutionId Id { get; } = id;

    public bool IsProposedBy(TeamSpaceId space) => file.Filed.Author.Space == space;

    public EvolutionFile File() => file;
}
