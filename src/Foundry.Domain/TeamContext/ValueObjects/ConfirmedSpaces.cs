using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The team spaces a person read a repository already belongs to, and confirmed (A2.8): a space that got it since is not among
/// them, so the confirmation is asked again.
/// </summary>
public sealed record ConfirmedSpaces(IReadOnlyCollection<TeamSpaceId> Spaces)
{
    /// <summary>Nothing read, nothing confirmed.</summary>
    public static ConfirmedSpaces None { get; } = new([]);

    /// <summary>Every owner beside the space asked for, as long as one of them was not read; none once each was.</summary>
    internal IReadOnlyList<TeamSpaceId> Missing(IReadOnlyList<TeamSpaceId> owners, TeamSpaceId asked)
    {
        List<TeamSpaceId> others = [.. owners.Where(owner => owner != asked)];
        return others.All(Spaces.Contains) ? [] : others;
    }
}
