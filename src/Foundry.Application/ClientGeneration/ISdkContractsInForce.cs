using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port (EP-007): the contract in force of an API as the catalogue the last pass kept tells it, and the mock that serves a version of it.</summary>
public interface ISdkContractsInForce
{
    /// <summary>The version in force; none for an API the catalogue does not hold, or whose contract or version is only proposed.</summary>
    Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The changes this version brought whose migration guide the owner team published.</summary>
    Task<IReadOnlyList<SdkGuidedChangeViewModel>> GuidedChangesOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The address of the mock of this version; refused with <see cref="SdkContractUnreadableException"/> when Foundry knows no address of Microcks.</summary>
    string MockOf(ApiIdentity api);
}
