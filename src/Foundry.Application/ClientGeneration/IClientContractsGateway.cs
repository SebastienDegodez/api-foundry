using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the contract of an API as the catalogue of the Foundry instance serves it to the person, with their identity
/// (EP-004-S02 Q6): the command sees no more than the page. An API the catalogue does not serve to them is refused by the
/// instance as an API it does not hold.
/// </summary>
public interface IClientContractsGateway
{
    /// <summary>
    /// The contract in force, or the one of <paramref name="version"/> when one is given, the version a lock fixes
    /// (EP-004-S04); a version the catalogue no longer serves is refused with <see cref="LockedVersionNotServedException"/>.
    /// </summary>
    Task<ServedClientContract> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken);
}
