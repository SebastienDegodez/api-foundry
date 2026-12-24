using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port of <see cref="FollowSdkContractsUseCase"/> (EP-007), read only, for one pass: the version of an API now in force
/// (<see cref="ISdkContractsInForce"/>), where its text is in git (<see cref="ISdkContractOriginsGateway"/>), and what the forge
/// knows the SDK repository by (<see cref="ISdkRepositoryIdentitiesGateway"/>). It bounds what a pass asks of the forge.
/// </summary>
public interface ISdkContractSources
{
    Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>
    /// Where the text of this version is; none when it was not found, which is told once and looked for again some hours later,
    /// or when this pass already looked for as many as it may: the next one does.
    /// </summary>
    Task<ContractOrigin?> OriginOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    Task<SdkRepositoryIdentity?> IdentityOfAsync(SdkTarget target, CancellationToken cancellationToken);
}
