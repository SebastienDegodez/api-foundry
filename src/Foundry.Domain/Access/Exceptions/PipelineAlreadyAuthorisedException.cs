using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Refusal: the pipeline of this repository is already authorised for this API (EP-007), under this name or the one it had.</summary>
public sealed class PipelineAlreadyAuthorisedException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineAlreadyAuthorised";

    /// <summary>The name it is authorised under.</summary>
    public RepositoryName Repository { get; } = repository;
}
