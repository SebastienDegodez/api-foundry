using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue: the OpenAPI contract of each API the last pass kept, so that another context
/// judges it without asking Microcks again. Implemented by <c>KeptContracts</c> of the catalogue.
/// </summary>
public interface IKeptContracts
{
    /// <summary>The APIs with an OpenAPI contract, each in the version the catalogue shows: never one whose contract is only proposed; none before the first pass.</summary>
    Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken);

    /// <summary>The text of the contract of this version of the API; none while no pass kept it.</summary>
    Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
