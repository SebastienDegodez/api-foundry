using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the API is open to the company, and no pass will write a contract to generate from until someone of the platform
/// acts (EP-006-S10): waiting is of no use. It does not say what is missing, which is not for a partner to know.
/// </summary>
public sealed class PartnerContractUnavailableException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerContractUnavailable";

    public ApiName Api { get; } = api;
}
