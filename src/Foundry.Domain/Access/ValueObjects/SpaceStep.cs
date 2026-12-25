namespace Foundry.Domain.Access;

/// <summary>What an administrator did of a team space.</summary>
public enum SpaceStep
{
    /// <summary>They created it.</summary>
    Creation = 1,

    /// <summary>They gave it another name, or its first one when it was born from a group, a role or the settings.</summary>
    Renaming = 2,
}
