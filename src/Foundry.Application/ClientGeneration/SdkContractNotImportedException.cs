using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: Foundry imported no such contract for the SDK of the API (EP-007): none yet, or none of that repository at that
/// commit, whether they exist or not.
/// </summary>
public sealed class SdkContractNotImportedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkContractNotImported";

    public ApiName Api { get; } = api;
}
