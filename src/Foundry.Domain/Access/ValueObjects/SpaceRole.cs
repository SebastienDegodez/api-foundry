namespace Foundry.Domain.Access;

/// <summary>
/// What the members of a group may do in a team space (A2.2), from the weakest to the strongest: a stronger role holds every
/// right of a weaker one.
/// </summary>
public enum SpaceRole
{
    /// <summary>Reads the team space and changes nothing.</summary>
    Reader = 1,

    /// <summary>Works in the team space: generates, reviews, opens pull requests.</summary>
    Contributor = 2,

    /// <summary>Manages the team space, its APIs and its members.</summary>
    Administrator = 3,
}
