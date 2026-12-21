namespace Foundry.Domain.Catalogue;

/// <summary>
/// The declaration of a partner company (FR-603), traced with who made it and when: « déclarée par Nadia le 2027-01-06 »;
/// without trace for a company the platform seeds by its settings.
/// </summary>
public sealed record PartnerDeclaration(FederatedCompany Declared, PartnerDecisionTrace? Trace)
{
    /// <summary>Whether the platform seeds the company by its settings, rather than an administrator declaring it.</summary>
    public bool IsSeeded => Trace is null;
}
