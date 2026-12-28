using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the files of the project of an SDK, in its language (EP-007): what the Kiota Foundry pins writes in its folder of generated code
/// from the contract (Q1), and what Foundry creates once beside it from its model (the folder of the team and its README, the file of the project, the
/// tests against the mock, the CI, README.md, CHANGELOG.md), pinned to the versions of Foundry (Q3).
/// </summary>
public interface ISdkProjectsGateway
{
    Task<SdkFiles> GeneratedAsync(SdkProject project, SdkContract contract, CancellationToken cancellationToken);

    /// <summary>The files created once, the CI the one of the forge of the repository.</summary>
    SdkFiles CreatedOnce(SdkProject project, SdkContract contract, Forge forge);
}
