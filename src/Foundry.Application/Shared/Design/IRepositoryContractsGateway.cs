using Foundry.Domain.Design;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the contract written at a place of a repository; none when there is no such file.</summary>
public interface IRepositoryContractsGateway
{
    /// <summary>The contract at that location; none when there is no such file.</summary>
    ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken);
}
