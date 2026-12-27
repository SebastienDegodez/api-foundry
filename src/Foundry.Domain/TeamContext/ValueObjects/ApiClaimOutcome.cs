namespace Foundry.Domain.TeamContext;

/// <summary>Where the last claim of a team space on an API stands, as the space reads it (A4.9); one withdrawn has no outcome.</summary>
public enum ApiClaimOutcome
{
    /// <summary>It waits for an administrator of the instance.</summary>
    Waiting = 1,

    /// <summary>An administrator refused it; the space may claim the API again.</summary>
    Refused = 2,

    /// <summary>An administrator validated it: the API belongs to the space.</summary>
    Validated = 3,

    /// <summary>It closed by itself: the space received the API another way.</summary>
    ClosedAsYours = 4,

    /// <summary>It closed by itself: the API belongs to another team.</summary>
    ClosedElsewhere = 5,

    /// <summary>It closed for good when the space was archived (A2.2).</summary>
    ClosedByArchiving = 6,
}
