using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue (EP-007): the version in force of an API in the catalogue the last pass kept, and
/// the address of the mock of a version, so that another context follows the contracts in force without reading the catalogue.
/// Implemented by <c>ContractsInForce</c> of the catalogue.
/// </summary>
public interface IContractsInForce
{
    /// <summary>None for an API the catalogue does not hold, whose contract is only proposed from its traffic, whose version is only proposed by a pull request (FR-405), or that no team owns (A4.2).</summary>
    Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The same version, still told while Microcks serves a version a pull request proposes: the last one that was in force. None for an API the catalogue does not hold, whose contract is only proposed from its traffic, or that no team owns.</summary>
    Task<ApiVersion?> LastVersionOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The changes the comparison of this version found whose migration guide the owner team published (FR-304); none once a later version is compared.</summary>
    Task<IReadOnlyList<GuidedChangeViewModel>> GuidedChangesOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>None when Foundry knows no address of Microcks.</summary>
    string? MockOf(ApiIdentity api);
}
