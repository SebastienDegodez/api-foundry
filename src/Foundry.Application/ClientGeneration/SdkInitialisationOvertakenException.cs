using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the branch of the initialisation changed while Foundry wrote it, most often another click on the same repository
/// (EP-007). This one stops there and opens no pull request; the other one goes on.
/// </summary>
public sealed class SdkInitialisationOvertakenException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkInitialisationOvertaken";

    public RepositoryName Repository { get; } = repository;
}
