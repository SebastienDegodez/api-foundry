using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ImportPartnerCompanyCommand"/> (FR-601, FR-603, NFR-A02): for an administrator of the instance alone
/// (<see cref="IUserAuthorization.RequireAdministrator"/>). The company of the file is declared by the rules of any declaration
/// (<see cref="PartnerDeclarationRules.Admit(PartnerCompanyChange)"/>, <see cref="PartnerCompanies.Admit"/>), and its openings are proposed to the teams that
/// own the APIs, in one decision: a refusal keeps nothing. It opens nothing: only the owner team of an API opens it. An API the
/// administrator does not see in the catalogue, private to another team or absent, is not proposed. Refused with
/// <see cref="CatalogueNotReadYetException"/> before the first pass: every opening would be lost.
/// </summary>
public sealed class ImportPartnerCompanyUseCase(
    IUserAuthorization authorization, IPartnerImportSources sources, IKeptCatalogueGateway catalogue, IPartnerCompanyJournalGateway companies, TimeProvider clock)
{
    public async Task HandleAsync(ImportPartnerCompanyCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var (id, file, by) = command;
        var (company, openings) = sources.Read(file);
        var seen = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken) ?? throw new CatalogueNotReadYetException();
        var known = await companies.ReadAsync(cancellationToken);
        var declared = PartnerCompanyChange.Declaring(company.Beginning(known.Journal));
        sources.Rules().Admit(declared);
        known.Admit(declared);
        var signed = new PartnerSignature(id, new PartnerDecisionTrace(by, clock.GetUtcNow()));
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await companies.RecordAsync(new PartnerCompanyImport(declared, signed, ProposedOpenings.Among(seen.Entries, openings.Named.ToHashSet())), budget.Token);
    }
}
