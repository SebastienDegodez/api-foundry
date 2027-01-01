using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The evolutions of contracts the agents propose (FR-204), kept until a person decides, and after.</summary>
public interface IContractEvolutionRepository
{
    /// <summary>Keeps this evolution; one of the same identifier is left as it is.</summary>
    Task AddAsync(ContractEvolution evolution, CancellationToken cancellationToken);

    /// <summary>The evolutions proposed for these APIs, whatever the team that proposes them.</summary>
    Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);
}
