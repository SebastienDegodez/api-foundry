using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The partner companies of the platform, first-class collection (FR-601, FR-603), by name: those its settings seed and those
/// an administrator declared. One company per slug, and one per issuer: an issuer ties an identity to one company alone.
/// </summary>
public sealed class PartnerCompanies : IEnumerable<PartnerDeclaration>
{
    private readonly IReadOnlyList<PartnerDeclaration> declarations;

    private PartnerCompanies(IEnumerable<PartnerDeclaration> declarations)
    {
        this.declarations = [.. declarations.OrderBy(declaration => declaration.Declared.Company.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(declaration => declaration.Declared.Id.Value, StringComparer.Ordinal)];
    }

    /// <summary>No partner company.</summary>
    public static PartnerCompanies None { get; } = new([]);

    public static PartnerCompanies Of(IEnumerable<PartnerDeclaration> declarations) => new(declarations);

    /// <summary>The company of this slug; none when the platform does not know it.</summary>
    public PartnerDeclaration? Find(PartnerCompanyId company) => declarations.FirstOrDefault(declaration => declaration.Declared.Id == company);

    /// <summary>The company whose people this issuer federates; none for any other issuer.</summary>
    public PartnerDeclaration? FederatedBy(PartnerIssuer issuer) => declarations.FirstOrDefault(declaration => declaration.Declared.Issuer == issuer);

    /// <summary>The name of a company (« Lumen Bank »); its slug for a company the platform no longer knows.</summary>
    public string NameOf(PartnerCompanyId company) => Find(company)?.Declared.Company.Name ?? company.Value;

    /// <summary>
    /// Admits this new company: refused with <see cref="PartnerCompanyAlreadyDeclaredException"/> when its slug is already one
    /// of them, seeded or declared, and with <see cref="PartnerIssuerTakenException"/> when its issuer federates another one.
    /// </summary>
    public void Admit(FederatedCompany company)
    {
        if (Find(company.Id) is { } known)
        {
            throw new PartnerCompanyAlreadyDeclaredException(known.Declared.Company.Name);
        }

        if (FederatedBy(company.Issuer) is { } holder)
        {
            throw new PartnerIssuerTakenException(holder.Declared.Company.Name);
        }
    }

    public IEnumerator<PartnerDeclaration> GetEnumerator() => declarations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
