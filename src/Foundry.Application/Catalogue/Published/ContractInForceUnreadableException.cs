using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published refusal of <see cref="IOwnedContracts"/> (EP-007): the contract in force of the API cannot be read now, as
/// Foundry knows no address of Microcks or Microcks holds no readable text of it. The downstream context tells it in its
/// own words.
/// </summary>
public sealed class ContractInForceUnreadableException(ApiName api) : Exception("ContractInForceUnreadable")
{
    public ApiName Api { get; } = api;
}
