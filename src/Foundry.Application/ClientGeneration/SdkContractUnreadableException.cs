using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the contract in force of the API cannot be read now, Foundry knowing no address of Microcks or Microcks holding no
/// text of it (EP-007). Nothing is written; the initialisation may be asked again.
/// </summary>
public sealed class SdkContractUnreadableException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkContractUnreadable";

    public ApiName Api { get; } = api;
}
