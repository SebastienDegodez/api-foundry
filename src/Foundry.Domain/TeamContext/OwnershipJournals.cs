using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The two journals that give the APIs their owners: the assignments (A4.1) and the repositories of the team spaces (A2.8). Read together,
/// they tell whether an API had an owner at some time since a given point, even once it has lost it.
/// </summary>
public sealed record OwnershipJournals(ApiAssignments Assignments, SpaceRepositories Repositories)
{
    /// <summary>The same journals, which know the spaces archived.</summary>
    internal OwnershipJournals Archiving(ArchivedSpaces archived) => new(Assignments.Archiving(archived), Repositories.Archiving(archived));

    /// <summary>Where all are now, for a claim of this space on an API imported from these repositories.</summary>
    internal ApiClaimPoint Now(TeamSpaceId space, ValueList<RepositoryName> importedFrom) =>
        new(new OwnershipPoint(new OwnershipDecisionCount(Assignments.Count, Repositories.DecisionCount), importedFrom), Assignments.Archived.TimesArchived(space));

    /// <summary>Whether this space was archived since then, restored or not.</summary>
    internal bool ArchivedSince(TeamSpaceId space, ApiClaimPoint since) => since.Archivings < Assignments.Archived.TimesArchived(space);

    /// <summary>
    /// Whether this API, imported from these repositories, was given or taken from a space since then: whatever was decided of it, it had
    /// an owner before or after. A decision on a repository it was imported from then counts too, wherever its importers read it now.
    /// </summary>
    internal bool Decided(ApiName api, IReadOnlyCollection<RepositoryName> repositories, OwnershipPoint since) =>
        Assignments.Decided(api, since.Counted.Assignments) || Repositories.Decided([.. repositories, .. since.ImportedFrom], since.Counted.Repositories);
}
