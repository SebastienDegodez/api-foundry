namespace Foundry.Domain.Catalogue;

/// <summary>A declaration typed by an administrator, a change or a withdrawal of a partner company (FR-603): it proposes no opening.</summary>
public sealed record OrdinaryPartnerCompanyDecision(PartnerCompanyChange Change, PartnerSignature By) : PartnerCompanyDecision(Change, By);
