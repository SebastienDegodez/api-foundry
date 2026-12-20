using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the contract in force of an API as the catalogue of the Foundry instance serves it to the person, with their
/// identity (EP-004-S02 Q6): the command sees no more than the page. An API the catalogue does not serve to them is refused
/// by the instance as an API it does not hold.
/// </summary>
public interface IClientContractsGateway
{
    Task<ServedClientContract> ServedAsync(ApiName api, CancellationToken cancellationToken);
}
