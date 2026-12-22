using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the API has no contract in force to initialise its SDK repository from, its contract being only proposed from its
/// traffic or the catalogue no longer holding it (EP-007). Nothing is written.
/// </summary>
public sealed class SdkContractNotInForceException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkContractNotInForce";

    public ApiName Api { get; } = api;
}
