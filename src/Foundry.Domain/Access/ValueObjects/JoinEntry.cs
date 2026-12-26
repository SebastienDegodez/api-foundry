namespace Foundry.Domain.Access;

/// <summary>One entry of the journal of the requests to join the team spaces (A2.10). Appended, never rewritten.</summary>
public sealed record JoinEntry(JoinChange Change, JoinMoment Moment)
{
    /// <summary>Where this entry leaves the request; none once it is withdrawn.</summary>
    public JoinStanding? Standing => Change.Step switch
    {
        JoinStep.Asking => JoinStanding.Waiting,
        JoinStep.Refusal => JoinStanding.Refused,
        _ => null,
    };
}
