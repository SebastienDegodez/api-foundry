using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Refusal: Foundry cannot read this repository of the team on its forge (EP-007), and so does not know it.</summary>
public sealed class PipelineRepositoryNotReadableException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineRepositoryNotReadable";

    public RepositoryName Repository { get; } = repository;
}
