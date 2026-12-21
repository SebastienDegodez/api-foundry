using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The partner companies of the platform (FR-603, Q4): those its settings seed (<paramref name="seeded"/>) and those an
/// administrator declared, which <paramref name="declared"/> keeps. A company seeded wins over a declaration of the same slug
/// or of the same issuer, made before the setting was: one slug, one issuer, one company.
/// </summary>
internal sealed class KnownPartnerCompanies(IReadOnlyList<PartnerDeclaration> seeded, IPartnerCompanyJournalGateway declared) : IPartnerCompanyJournalGateway
{
    public async Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken) =>
        PartnerCompanies.Of([.. seeded, .. (await declared.ReadAsync(cancellationToken)).Where(IsNotSeeded)]);

    public Task RecordAsync(PartnerDeclarationId id, PartnerDeclaration declaration, CancellationToken cancellationToken) =>
        declared.RecordAsync(id, declaration, cancellationToken);

    private bool IsNotSeeded(PartnerDeclaration kept) =>
        seeded.All(company => company.Declared.Id != kept.Declared.Id && company.Declared.Issuer != kept.Declared.Issuer);
}
