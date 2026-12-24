using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The partner company an administrator changes or withdraws (FR-603): one the platform knows, else
/// <see cref="PartnerCompanyUnknownException"/>; one an administrator declared, else <see cref="PartnerCompanySeededException"/>;
/// and one no decision was made about since they read it, else <see cref="PartnerCompanyChangedException"/>.
/// </summary>
internal static class DecidedPartnerCompany
{
    public static FederatedCompany In(PartnerCompanies companies, PartnerCompanyRead read)
    {
        var named = PartnerCompanyId.IsPartnerCompany(read.Company) ? companies.WithSlugOf(new PartnerCompanyId(read.Company)) : null;
        var (company, _) = named ?? throw new PartnerCompanyUnknownException(read.Company);
        if (named.IsSeeded)
        {
            throw new PartnerCompanySeededException(company.Company.Name);
        }

        return companies.Journal.LastAbout(company.Id)?.By.Id.Text == read.Revision ? company : throw new PartnerCompanyChangedException(company.Company.Name);
    }
}
