using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerPortalQuery"/> (FR-603, NFR-07): the portal of the company of the person signed in, at its
/// own address. The address of another company, that of a company that does not exist, and any address for a person of no
/// partner company all answer <see cref="PartnerPageNotFoundException"/>, the same refusal with nothing in it.
/// </summary>
public sealed class ReadPartnerPortalUseCase(IPartnerCompaniesGateway companies, IUserAuthorization authorization)
{
    public async Task<PartnerPortalViewModel> HandleAsync(ReadPartnerPortalQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var known = await companies.ReadAsync(cancellationToken);
        return authorization.PartnerCompany() is { } own && own.Value == query.Company
            ? new PartnerPortalViewModel(own.Value, known.NameOf(own))
            : throw new PartnerPageNotFoundException();
    }
}
