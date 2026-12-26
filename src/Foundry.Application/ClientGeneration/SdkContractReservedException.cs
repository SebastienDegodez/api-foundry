using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the contract an SDK is generated from is read by the CI of its repository, on its default branch, and by the owner
/// team of the API (EP-007). The same for an API without SDK repository or that does not exist, so that it tells nothing of it.
/// </summary>
public sealed class SdkContractReservedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SdkContractReserved";

    public ApiName Api { get; } = api;

    /// <summary>What was refused, for the log of Foundry and never for the caller; none for a person.</summary>
    public SdkRunRefused? Refused { get; init; }
}
