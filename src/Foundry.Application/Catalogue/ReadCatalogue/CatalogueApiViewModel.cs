using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// An API of the catalogue: its name and version as Microcks names them, its owner (teams, common or unknown), its
/// protocol and when Microcks imported it (none when Microcks gives no date); and the dated summary of its audit, never its
/// detail (EP-001-S03).
/// </summary>
public sealed record CatalogueApiViewModel(ApiIdentity Api, ApiOwner Owner, string Protocol, DateTimeOffset? ImportedAt, CatalogueAuditViewModel Audit);
