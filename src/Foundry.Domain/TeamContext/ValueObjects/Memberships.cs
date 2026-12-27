using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The team spaces a person belongs to at some moment, directly or by a group, a reader's included, and those among them that an administrator
/// vouched for and that they contribute to: belonging is told by the session alone, contributing is not.
/// </summary>
public sealed record Memberships(IReadOnlyCollection<TeamSpaceId> Spaces, IReadOnlyCollection<TeamSpaceId> Contributed)
{
    /// <summary>Whether they belong to this space, whatever their role.</summary>
    internal bool Hold(TeamSpaceId space) => Spaces.Contains(space);

    /// <summary>Whether they contribute to another space than this one: a reader does not.</summary>
    internal bool ContributeBeside(TeamSpaceId space) => Contributed.Any(contributed => contributed != space);
}
