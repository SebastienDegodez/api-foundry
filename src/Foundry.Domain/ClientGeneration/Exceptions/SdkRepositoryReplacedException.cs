using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the repository that now holds the name of the SDK repository is not the one Foundry imported the contracts for: it
/// was deleted, then created again, or the name was taken (EP-007). Nothing is imported nor started for it.
/// </summary>
public sealed class SdkRepositoryReplacedException(RepositoryName repository, SdkRepositoryIdentity now) : Exception(Reason + ": " + repository.Value)
{
    /// <summary>The reason code of the refusal, which the log of the pass tells with the name of the repository.</summary>
    public const string Reason = "SdkRepositoryReplaced";

    public RepositoryName Repository { get; } = repository;

    /// <summary>What the forge knows the repository that now holds the name by.</summary>
    public SdkRepositoryIdentity Now { get; } = now;
}
