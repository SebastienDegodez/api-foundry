namespace Foundry.Domain.SharedKernel;

/// <summary>
/// An API that a decision would leave without owner, and the partner companies that would no longer read it (A4.2): what the person
/// deciding reads before it is withdrawn from them. Shared kernel.
/// </summary>
public sealed record LostPartnerAccess(ApiName Api, IReadOnlyList<NamedPartner> Partners)
{
    /// <summary>One text per company, <c>lumen-bank:api-facture</c>, which a confirmation gives back.</summary>
    public IReadOnlyList<string> Keys() => [.. Partners.Select(partner => partner.Company.Value + ":" + Api.Value)];
}
