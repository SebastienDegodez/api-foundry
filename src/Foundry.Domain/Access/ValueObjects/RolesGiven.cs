namespace Foundry.Domain.Access;

/// <summary>
/// How many times a role was ever given to someone in a team space, the withdrawals left out: it only grows, so that « since then » is told
/// without comparing the clocks of two replicas.
/// </summary>
public sealed record RolesGiven(int Times)
{
    /// <summary>How many times the team space had been archived: archiving it closes for good what was asked of it before.</summary>
    public int Archivings { get; init; }
}
