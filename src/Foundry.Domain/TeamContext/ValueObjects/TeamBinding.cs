using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>An administrator's binding of repositories to a team space (E1.1).</summary>
public sealed record TeamBinding(TeamSpaceId TeamSpace, RepositoryScope Scope)
{
    public bool Covers(RepositoryName repository) => Scope.Covers(repository);

    /// <summary>Whether it names this very repository, whatever the case, not only its owner.</summary>
    internal bool Names(RepositoryName repository) => Scope.Repository()?.IsThatOf(repository) == true;

    /// <summary>Whether this binding is narrower than the other: its scope is a repository, the other's an owner.</summary>
    public bool NarrowerThan(TeamBinding other) => Scope.Narrowness() > other.Scope.Narrowness();
}
