using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the application of Foundry is not installed on the repository, or there is none of this name (FR-604).</summary>
public sealed class SandboxRepositoryNotReachableException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SandboxRepositoryNotReachable";

    public RepositoryName Repository { get; } = repository;
}
