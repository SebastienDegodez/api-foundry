using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Refusal: the contract in force of this API cannot be read for now (EP-007), for a pipeline trusted with it.</summary>
public sealed class PipelineContractUnreadableException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineContractUnreadable";

    public ApiName Api { get; } = api;
}
