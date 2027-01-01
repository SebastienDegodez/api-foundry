using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The evolutions of contracts the agents propose (FR-204), kept until a person decides, and after.</summary>
public interface IContractEvolutionRepository
{
    /// <summary>Keeps this evolution; one of the same identifier is left as it is.</summary>
    Task AddAsync(ContractEvolution evolution, CancellationToken cancellationToken);

    /// <summary>The evolutions proposed for these APIs, whatever the team that proposes them.</summary>
    Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);

    /// <summary>The evolutions the agents of this team space proposed, whatever the API.</summary>
    Task<IReadOnlyList<ContractEvolution>> ProposedByAsync(TeamSpaceId space, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps the decision made on an evolution this repository gave; refused with <see cref="ProposalChangedMeanwhileException"/> when it was
    /// decided meanwhile.
    /// </summary>
    Task SaveAsync(ContractEvolution evolution, CancellationToken cancellationToken);
}
