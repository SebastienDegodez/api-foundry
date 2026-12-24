using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerCompanyImportQuery"/> (FR-601, NFR-A02): for an administrator of the instance alone, what became
/// of each API the file names: the journals tell what the import proposed, and what its team decided already; of the others, the catalogue they see tells the one no
/// team owns from the one it does not hold for them, private to another team and absent alike.
/// </summary>
public sealed class ReadPartnerCompanyImportUseCase(
    IUserAuthorization authorization, IPartnerCompanyFilesGateway files, IKeptCatalogueGateway catalogue, IPartnerCompaniesGateway companies,
    IKeptPartnerDecisionsGateway decisions)
{
    public async Task<PartnerCompanyImportViewModel> HandleAsync(ReadPartnerCompanyImportQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var (company, openings) = files.Read(query.File);
        var decided = await decisions.ReadAsync(cancellationToken);
        var proposed = (await companies.ReadAsync(cancellationToken)).Journal.ProposedBy(query.Id).ToDictionary(opening => opening.Api, decided.Concern);
        var seen = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken) ?? throw new CatalogueNotReadYetException();
        var held = seen.Entries.Select(entry => entry.Api.Identity.Name).ToHashSet();
        var taken = openings.Named.Where(proposed.ContainsKey).ToLookup(api => proposed[api]);
        var others = openings.Named.Where(api => !proposed.ContainsKey(api)).ToLookup(held.Contains);
        return new(company.Company.Name, [.. taken[false]], [.. taken[true]], [.. others[true]], [.. others[false]], openings.Unnamed);
    }
}
