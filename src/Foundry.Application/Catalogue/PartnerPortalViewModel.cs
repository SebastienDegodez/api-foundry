using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The portal of a partner company at one of its addresses (FR-603): the slug and the name of the company and the address its
/// portal answers at now, which a former address leads to; nothing else of it.
/// </summary>
public sealed record PartnerPortalViewModel(string Company, string Name, string Address)
{
    internal static PartnerPortalViewModel Of(PartnerCompanies companies, FederatedCompany company) =>
        new(company.Id.Value, company.Company.Name, companies.AddressOf(company).Value);
}
