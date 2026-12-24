using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: Foundry's application is not installed on the repository (its identity does not see it, on Azure DevOps), or the repository does not exist on its forge; Foundry
/// never creates it (EP-007).
/// </summary>
public sealed class SdkRepositoryNotReachableException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryNotReachable";

    /// <summary>The same on Azure DevOps, where Foundry has an identity to grant rights to and no application to install.</summary>
    public const string AzureDevOpsReason = "SdkRepositoryNotVisible";

    public RepositoryName Repository { get; } = repository;

    /// <summary>The reason code of the refusal on the forge of the repository.</summary>
    public string Code => Repository.Forge == Forge.AzureDevOps ? AzureDevOpsReason : Reason;
}
