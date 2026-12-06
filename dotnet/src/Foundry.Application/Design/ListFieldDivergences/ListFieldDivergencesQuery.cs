using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Query: each contract a team space owns or shares compared with the calls of its flows, field by field (E2.9, E2.11).</summary>
public sealed record ListFieldDivergencesQuery(TeamSpaceId TeamSpaceId);
