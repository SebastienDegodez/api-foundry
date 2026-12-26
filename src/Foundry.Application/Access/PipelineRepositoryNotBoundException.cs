using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Refusal: this repository is not bound to the team that owns the API (EP-007); the same for a repository that does not exist.</summary>
public sealed class PipelineRepositoryNotBoundException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineRepositoryNotBound";

    public RepositoryName Repository { get; } = repository;
}
