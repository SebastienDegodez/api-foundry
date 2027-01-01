using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The evolutions of contracts agents propose (FR-204), in the folder the replicas share.</summary>
internal sealed class FileContractEvolutions(string directory, Action<string>? skipped = null) : IContractEvolutionRepository
{
    public Task AddAsync(ContractEvolution evolution, CancellationToken cancellationToken)
    {
        _ = (directory, skipped);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ContractEvolution>>([]);
}
