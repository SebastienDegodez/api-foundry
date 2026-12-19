using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the « Calendrier » panel of the « Changements » page of an API (FR-305, NFR-03); the teams of the person are read by the use case.
/// </summary>
public sealed record ReadApiCalendarQuery(ApiName Api);
