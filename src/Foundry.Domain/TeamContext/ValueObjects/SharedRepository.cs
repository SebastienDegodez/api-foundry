using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>A repository a team space holds by name, and the other spaces that own it with it (A2.8).</summary>
public sealed record SharedRepository(RepositoryName Repository, ValueList<TeamSpaceId> With);
