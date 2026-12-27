using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Refusal (A2.9): this API is deleted already, by the same person or by another administrator meanwhile.</summary>
public sealed class ApiAlreadyDeletedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiAlreadyDeleted";

    public ApiName Api { get; } = api;
}
