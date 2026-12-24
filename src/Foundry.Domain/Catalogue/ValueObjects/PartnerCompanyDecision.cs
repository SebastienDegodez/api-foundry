namespace Foundry.Domain.Catalogue;

/// <summary>
/// One entry of the journal of the partner companies (FR-603): a declaration, a change or a withdrawal, and who decided it and
/// when. Appended, never rewritten: « Nadia · 2027-02-10 · Lumen Bank · retrait ».
/// </summary>
public sealed record PartnerCompanyDecision(PartnerCompanyChange Change, PartnerSignature By);

/// <summary>The identifier of a decision about a partner company, given by the entry point, and who made it and when.</summary>
public sealed record PartnerSignature(PartnerDeclarationId Id, PartnerDecisionTrace Trace);
