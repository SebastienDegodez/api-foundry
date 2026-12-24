namespace Foundry.Domain.Catalogue;

/// <summary>
/// The declaration of a partner company from the file it was exported to (FR-601, FR-603), and the openings it proposes to the
/// teams that own the APIs: one decision, so that a company is never declared without them, nor they without it.
/// </summary>
public sealed record PartnerCompanyImport(PartnerCompanyChange Change, PartnerSignature By, ProposedOpenings Proposed) : PartnerCompanyDecision(Change, By);
