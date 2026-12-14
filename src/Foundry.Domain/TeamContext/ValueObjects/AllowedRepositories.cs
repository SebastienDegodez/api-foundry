using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The repositories a team space may read contracts from and open pull requests into (E1.1, E1.5, §11 Isolation): those its
/// <c>.foundry/config.yaml</c> names, on their forge. Deny by default: a team space that names none reaches no repository.
/// </summary>
public sealed class AllowedRepositories
{
    private readonly ValueList<RepositoryName> repositories;

    public AllowedRepositories(IEnumerable<RepositoryName> repositories)
    {
        this.repositories = new ValueList<RepositoryName>(repositories);
    }

    /// <summary>No repository at all.</summary>
    public static AllowedRepositories None() => new([]);

    /// <summary>The repositories, in the order the settings name them (E5.3).</summary>
    public IReadOnlyList<RepositoryName> Names() => repositories;

    /// <summary>Whether the team space may reach this repository, on this forge.</summary>
    public bool Allows(RepositoryName repository) => repositories.Contains(repository);

    /// <summary>
    /// Whether the team space may reach this repository (E1.1, E1.5, E5.6, §11 Isolation): these settings must name it, and an
    /// administrator must have bound it to the team space. Deny by default. The bindings are read only when the settings name
    /// the repository, so a denied repository reads nothing more.
    /// </summary>
    public bool Reaches(RepositoryName repository, Func<BoundRepositories> bound) => Allows(repository) && bound().Covers(repository);
}
