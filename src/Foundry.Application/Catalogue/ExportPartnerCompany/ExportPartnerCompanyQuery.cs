namespace Foundry.Application.Catalogue;

/// <summary>Query: the file of the partner company of this slug and of the APIs open to it (FR-601, FR-603), for an administrator of the instance.</summary>
public sealed record ExportPartnerCompanyQuery(string Company);
