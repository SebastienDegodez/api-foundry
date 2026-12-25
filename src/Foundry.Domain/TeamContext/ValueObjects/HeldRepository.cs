namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a team space holds (A2.8), and whether the settings of the instance bind it: one that they do is taken off there alone.
/// </summary>
public sealed record HeldRepository(RepositoryScope Scope, bool Configured);
