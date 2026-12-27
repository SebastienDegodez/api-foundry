namespace Foundry.Domain.TeamContext;

/// <summary>A person of a team who validates the claim of another one (A4.6): their name, and their team spaces at that very moment.</summary>
public sealed record ClaimValidator(string Person, Memberships Memberships)
{
    /// <summary>What keeps them from answering this claim, whatever the others; none when nothing does.</summary>
    internal ClaimObstacle? ObstacleBefore(ApiClaimEntry claimed) => claimed.Change.Claim.Wanted.Space switch
    {
        var claiming when Memberships.Hold(claiming) => ClaimObstacle.MemberOfClaimingTeam,
        _ when Made(claimed) => ClaimObstacle.ClaimMadeByThemselves,
        var claiming when !Memberships.ContributeBeside(claiming) => ClaimObstacle.OtherTeamNeeded,
        _ => null,
    };

    /// <summary>Whether they made this claim, by the name the journal keeps, whatever its case: a doubt is for somebody else to settle.</summary>
    private bool Made(ApiClaimEntry claimed) => string.Equals(claimed.Moment.Trace.Person, Person, StringComparison.OrdinalIgnoreCase);
}
