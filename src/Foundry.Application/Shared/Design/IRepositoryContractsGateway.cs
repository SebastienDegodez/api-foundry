using Foundry.Domain.Design;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the contract written at a place of a repository; none when there is no such file.</summary>
public interface IRepositoryContractsGateway
{
    ContractDocument? ContractAt(ContractLocation location);

    /// <summary>The async twin of <see cref="ContractAt"/>: the same contract, read without blocking.</summary>
    ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken);
}
