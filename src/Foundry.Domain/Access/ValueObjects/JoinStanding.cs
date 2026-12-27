namespace Foundry.Domain.Access;

/// <summary>Where the last request of a person for a team space stands, as they read it; a request withdrawn or accepted has none.</summary>
public enum JoinStanding
{
    /// <summary>It waits for an answer.</summary>
    Waiting = 1,

    /// <summary>It was refused; the person may ask again.</summary>
    Refused = 2,

    /// <summary>It closed for good when the space was archived (A2.2).</summary>
    Closed = 3,
}
