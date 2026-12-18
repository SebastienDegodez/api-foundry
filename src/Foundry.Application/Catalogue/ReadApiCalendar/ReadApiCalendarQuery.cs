using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the « Calendrier » panel of the « Changements » page of an API (FR-305, NFR-03), for a person whose identity
/// names these teams.
/// </summary>
public sealed record ReadApiCalendarQuery(ApiName Api, IReadOnlyList<TeamSpaceId> Teams);
