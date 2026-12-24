using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Query: what became of the openings of a file once the import of this identifier was made (FR-601), for an administrator of the instance.</summary>
public sealed record ReadPartnerCompanyImportQuery(PartnerDeclarationId Id, ReadOnlyMemory<byte> File);
