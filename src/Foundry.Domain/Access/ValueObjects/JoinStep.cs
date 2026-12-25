namespace Foundry.Domain.Access;

/// <summary>
/// What was done of a request to join a team space. Accepting it is none of them: it is the decision that gives the role, in the journal of
/// the roles, which closes the request.
/// </summary>
public enum JoinStep
{
    /// <summary>The person asked.</summary>
    Asking = 1,

    /// <summary>The person took it back.</summary>
    Withdrawal = 2,

    /// <summary>An administrator refused it.</summary>
    Refusal = 3,
}
