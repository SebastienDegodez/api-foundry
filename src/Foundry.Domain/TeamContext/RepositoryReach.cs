using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// Whether a team space may reach a repository (E1.1, E1.5, E5.6, §11 Isolation): its settings must name it, and an
/// administrator must have bound it to the team space. Deny by default. The bindings are read only when the settings name
/// the repository, so a denied repository reads nothing more.
/// </summary>
public static class RepositoryReach
{
    public static bool Allows(AllowedRepositories settings, Func<BoundRepositories> bound, RepositoryName repository) =>
        settings.Allows(repository) && bound().Covers(repository);
}
