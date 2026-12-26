using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Refusal: this API has no contract in force (EP-007), for a pipeline trusted with it.</summary>
public sealed class PipelineContractNotInForceException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineContractNotInForce";

    public ApiName Api { get; } = api;
}
