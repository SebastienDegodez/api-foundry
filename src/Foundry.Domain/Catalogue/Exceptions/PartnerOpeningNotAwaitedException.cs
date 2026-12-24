using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Refusal: the opening of the API to the company is not, or no more, to be confirmed (FR-601): its team decided it since, or no
/// import proposed it to this team.
/// </summary>
public sealed class PartnerOpeningNotAwaitedException(ApiName api, string company) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PartnerOpeningNotAwaited";

    public ApiName Api { get; } = api;

    /// <summary>The name of the company.</summary>
    public string Company { get; } = company;
}
