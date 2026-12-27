namespace Foundry.Domain.Access;

/// <summary>What was decided of a team space.</summary>
public enum SpaceArchiveStep
{
    /// <summary>It was archived.</summary>
    Archiving = 1,

    /// <summary>It was restored.</summary>
    Restoration = 2,
}
