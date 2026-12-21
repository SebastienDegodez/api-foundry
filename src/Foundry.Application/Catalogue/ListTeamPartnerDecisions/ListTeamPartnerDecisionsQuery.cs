using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the openings and the closings of the APIs this team space owns to partner companies, as its decision journal
/// shows them (FR-601, AC-02 and AC-05 of #593).
/// </summary>
public sealed record ListTeamPartnerDecisionsQuery(TeamSpaceId TeamSpaceId);
