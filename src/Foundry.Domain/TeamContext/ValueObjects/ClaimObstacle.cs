namespace Foundry.Domain.TeamContext;

/// <summary>Why a person who does not administer the instance may not validate a claim on an API (A4.6, A4.8); each name is the reason code of the refusal.</summary>
public enum ClaimObstacle
{
    /// <summary>They contribute to no team space but the one that claims.</summary>
    OtherTeamNeeded = 1,

    /// <summary>They belong to the team space that claims, directly or by a group, whatever their role there.</summary>
    MemberOfClaimingTeam = 2,

    /// <summary>Several team spaces claim the API: an administrator of the instance chooses.</summary>
    SeveralTeamsClaim = 3,

    /// <summary>
    /// Validating would show the API outside the company again, to partners or to people not signed in: an administrator of the instance decides,
    /// as for an assignment, where they confirm the partners by name.
    /// </summary>
    ClaimKeptForAdministrator = 4,

    /// <summary>An administrator of the instance keeps every validation for themselves (A4.7).</summary>
    OtherTeamValidationDisabled = 5,

    /// <summary>They made the claim themselves, even if they left the team space since: nobody grants a right to themselves (principle 4).</summary>
    ClaimMadeByThemselves = 6,
}
