using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The two journals that give the APIs their owners: the assignments (A4.1) and the repositories of the team spaces (A2.8). Read together,
/// they tell whether an API had an owner at some time since a given point, even once it has lost it.
/// </summary>
public sealed record OwnershipJournals(ApiAssignments Assignments, SpaceRepositories Repositories)
{
    /// <summary>Where both are now.</summary>
    internal OwnershipPoint Now() => new(Assignments.Count, Repositories.DecisionCount);

    /// <summary>
    /// Whether this API, imported from these repositories, was given or taken from a space since then: whatever was decided of it, it had
    /// an owner before or after.
    /// </summary>
    internal bool Decided(ApiName api, IReadOnlyCollection<RepositoryName> repositories, OwnershipPoint since) =>
        Assignments.Decided(api, since.Assignments) || Repositories.Decided(repositories, since.Repositories);
}
