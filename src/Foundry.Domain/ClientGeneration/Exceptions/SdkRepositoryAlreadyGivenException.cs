using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the repository is already the SDK repository of another API or language; a repository serves one API in one
/// language only (EP-007 AC-03).
/// </summary>
public sealed class SdkRepositoryAlreadyGivenException(RepositoryName repository, SdkTarget holder) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryAlreadyGiven";

    public RepositoryName Repository { get; } = repository;

    /// <summary>The API and the language the repository already serves.</summary>
    public SdkTarget Holder { get; } = holder;
}
