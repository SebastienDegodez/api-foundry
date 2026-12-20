using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An API and a partner company it may be opened to (FR-601): what a decision of the owner team is about.</summary>
public sealed record PartnerOpening(ApiName Api, PartnerCompanyId Company);
