using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the API is open to the company, but the pass has not yet written the contract open to it since the last decision of
/// the owner team, or nothing of it is open (EP-006-S10). It says nothing of what was decided.
/// </summary>
public sealed class PartnerContractNotReadyException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerContractNotReady";

    public ApiName Api { get; } = api;
}
