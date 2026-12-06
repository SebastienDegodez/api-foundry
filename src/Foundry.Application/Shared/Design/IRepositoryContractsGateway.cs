using Foundry.Domain.Design;

namespace Foundry.Application.Shared.Design;

/// <summary>Port: the contract written at a place of a repository; none when there is no such file.</summary>
public interface IRepositoryContractsGateway
{
    ContractDocument? ContractAt(ContractLocation location);
}
