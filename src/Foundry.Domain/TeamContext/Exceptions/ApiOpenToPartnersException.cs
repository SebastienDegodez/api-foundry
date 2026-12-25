using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal: this API is open to partner companies, whose access follows it to its new owner (A4.3): the person must have read the name
/// of each before the API changes hands.
/// </summary>
public sealed class ApiOpenToPartnersException(ApiName api, IReadOnlyList<NamedPartner> partners) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiOpenToPartners";

    public ApiName Api { get; } = api;

    /// <summary>Every company it is open to, by name.</summary>
    public IReadOnlyList<NamedPartner> Partners { get; } = partners;
}
