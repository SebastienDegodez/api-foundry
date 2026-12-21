using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: Foundry's application is not installed on the repository, or the repository does not exist on its forge; Foundry
/// never creates it (EP-007).
/// </summary>
public sealed class SdkRepositoryNotReachableException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryNotReachable";

    public RepositoryName Repository { get; } = repository;
}
