using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the files of the .NET project of an SDK (EP-007): what the Kiota Foundry pins writes in its <c>Generated/</c> folder
/// from the contract (Q1), and what Foundry creates once beside it from its model (Custom/ and its README, the csproj, the
/// tests against the mock, the CI, README.md, CHANGELOG.md), pinned to the versions of .NET and Kiota of Foundry (Q3).
/// </summary>
public interface ISdkProjectsGateway
{
    Task<SdkFiles> GeneratedAsync(SdkProject project, ServedClientContract contract, CancellationToken cancellationToken);

    SdkFiles CreatedOnce(SdkProject project, ServedClientContract contract);
}
