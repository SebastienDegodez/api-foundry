using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the contract of an API as the catalogue of the Foundry instance serves it to the person, with their identity
/// (EP-004-S02 Q6): the command sees no more than the page. An API the catalogue does not serve to them is refused by the
/// instance as an API it does not hold. Or the contract the person holds, without an instance: it is the one in force,
/// whatever the version asked, under the name asked.
/// </summary>
public interface IClientContractsGateway
{
    /// <summary>The languages the instance offers a client of these contracts in; every one without an instance.</summary>
    Task<OfferedLanguages> OfferedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The contract in force, or the one of <paramref name="version"/> when one is given, the version a lock fixes
    /// (EP-004-S04); none for a version the catalogue no longer serves.
    /// </summary>
    Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken);
}
