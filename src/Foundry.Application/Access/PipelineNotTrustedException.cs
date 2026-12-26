using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Refusal of a pipeline that is not trusted with this API (EP-007): the same whatever is missing, and whether the API exists or not, so that it tells nothing of them.</summary>
public sealed class PipelineNotTrustedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PipelineNotTrusted";

    public ApiName Api { get; } = api;
}
