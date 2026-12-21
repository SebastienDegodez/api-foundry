using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: the version of the contract the catalogue served holds a separator of paths, so it names no file of
/// <c>src/Generated/</c> to hand the contract to Kiota in (FR-405, EP-004-S04); nothing is written.
/// </summary>
public sealed class ContractVersionUnnamableException(ApiVersion version) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContractVersionUnnamable";

    public ApiVersion Version { get; } = version;
}
