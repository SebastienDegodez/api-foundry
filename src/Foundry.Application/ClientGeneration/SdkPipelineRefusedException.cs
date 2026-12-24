using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: Azure DevOps, which answers and grants the rights, does not take the pipeline of an SDK repository, or does not run it
/// (EP-007); no pull request is opened, and the initialisation may be asked again once Azure DevOps is set right.
/// </summary>
public sealed class SdkPipelineRefusedException(RepositoryName repository) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkPipelineRefused";

    public RepositoryName Repository { get; } = repository;
}
