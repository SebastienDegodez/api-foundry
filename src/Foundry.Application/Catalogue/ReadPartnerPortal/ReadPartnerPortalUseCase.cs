using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerPortalQuery"/> (FR-603, NFR-07): the portal of the company of the person signed in, at its
/// own address, or at one it had before, which leads to it. The address of another company, that of a company that does not
/// exist or was withdrawn, and any address for a person of no partner company all answer
/// <see cref="PartnerPageNotFoundException"/>, the same refusal with nothing in it, after the same reading.
/// </summary>
public sealed class ReadPartnerPortalUseCase(IRecentPartnerCompaniesGateway companies, IUserAuthorization authorization)
{
    public async Task<PartnerPortalViewModel> HandleAsync(ReadPartnerPortalQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var known = await companies.ReadRecentAsync(cancellationToken);
        return known.At(query.Company) is { Declared: var company } && company.Id == authorization.PartnerCompany()
            ? PartnerPortalViewModel.Of(known, company)
            : throw new PartnerPageNotFoundException();
    }
}
