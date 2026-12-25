namespace Foundry.Domain.TeamContext;

/// <summary>What a decision does: it attaches this repository to this team space, or detaches it.</summary>
public sealed record RepositoryChange(RepositoryStep Step, SpaceRepository Subject);
