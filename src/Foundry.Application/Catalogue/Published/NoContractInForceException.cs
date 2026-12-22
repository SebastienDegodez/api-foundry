using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published refusal of <see cref="IOwnedContracts"/> (EP-007): the API has no contract in force the catalogue serves, as the
/// catalogue no longer holds it for these teams or its contract is only proposed from its traffic. The downstream context
/// tells it in its own words.
/// </summary>
public sealed class NoContractInForceException(ApiName api) : Exception("NoContractInForce")
{
    public ApiName Api { get; } = api;
}
