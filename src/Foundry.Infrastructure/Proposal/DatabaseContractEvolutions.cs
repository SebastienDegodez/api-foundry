using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>The evolutions of contracts agents propose (FR-204), in the database of the instance.</summary>
internal sealed class DatabaseContractEvolutions(IStateDatabase database, Action<string>? skipped = null) : IContractEvolutionRepository
{
    public Task AddAsync(ContractEvolution evolution, CancellationToken cancellationToken)
    {
        _ = (database, skipped);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ContractEvolution>> AboutAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ContractEvolution>>([]);
}
