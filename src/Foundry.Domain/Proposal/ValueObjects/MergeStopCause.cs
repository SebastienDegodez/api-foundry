namespace Foundry.Domain.Proposal;

/// <summary>
/// Why the team's rule of automatic merge keeps a proposal's pull request from being merged, or gives it up (E4.3,
/// E1.13): the rule is off, the repository is not the team's own, the proposal is not approved, an item is not the
/// rule's (a person decided it, it was withdrawn, or there is none) or the producer reported something, a check of
/// E1.10 fails, the pull request is closed, the forge reports conflicts or refuses the merge, the pull request is
/// not the one Foundry opened at the head it pushed (a commit pushed since, a pull request reopened or opened anew),
/// the repository is bound to other teams too, the merge awaited the forge longer than allowed, the pull request's
/// base is no longer the branch Foundry opened it on, a person merged it before the rule asked the forge to, or an administrator
/// assigned its API to another team (A4.1).
/// </summary>
public enum MergeStopCause
{
    RuleOff,
    NotTeamRepository,
    NotApproved,
    NotAcceptedByRule,
    ProducerReports,
    CheckFailed,
    PullRequestClosed,
    ForgeConflict,
    ForgeRefused,
    HeadChanged,
    SharedRepository,
    Expired,
    BaseChanged,
    MergedByPerson,
    NotTeamApi,
}

/// <summary>The written form of a <see cref="MergeStopCause"/>.</summary>
public static class MergeStopCauses
{
    /// <summary>The code of the cause: <c>not-accepted-by-rule</c>.</summary>
    public static string Code(this MergeStopCause cause) => EnumCodes.Kebab(cause.ToString());
}
