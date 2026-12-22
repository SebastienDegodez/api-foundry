using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the SDK repository is already initialised, its manifest on its default branch; it is the team's, and only a
/// regeneration changes its generated code (EP-007 AC-04).
/// </summary>
public sealed class SdkRepositoryAlreadyInitialisedException(RepositoryName repository, ApiVersion contract) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkRepositoryAlreadyInitialised";

    public RepositoryName Repository { get; } = repository;

    /// <summary>The version of the contract its code was generated from.</summary>
    public ApiVersion Contract { get; } = contract;
}
