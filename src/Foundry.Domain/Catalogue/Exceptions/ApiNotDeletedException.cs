using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Refusal (A2.9): this API is not deleted, or is one the person must not be told of: there is nothing to restore.</summary>
public sealed class ApiNotDeletedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiNotDeleted";

    public ApiName Api { get; } = api;
}
