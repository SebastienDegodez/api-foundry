namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerSignInQuery"/> (FR-603, NFR-07), for anyone, signed out: the company whose portal is at this
/// address, or was before, so that its people choose « Se connecter avec Lumen Bank ». It never lists the companies: only the
/// exact address of a portal names its company; any other one, that of a company withdrawn like that of an unknown one, answers
/// <see cref="PartnerPageNotFoundException"/>, after the same reading.
/// </summary>
public sealed class ReadPartnerSignInUseCase(IRecentPartnerCompaniesGateway companies)
{
    public async Task<PartnerPortalViewModel> HandleAsync(ReadPartnerSignInQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var known = await companies.ReadRecentAsync(cancellationToken);
        return known.At(query.Company) is { Declared: var company }
            ? PartnerPortalViewModel.Of(known, company)
            : throw new PartnerPageNotFoundException();
    }
}
