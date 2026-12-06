namespace Foundry.Domain.Design;

/// <summary>
/// What follows a divergence (E2.6, E2.10, §14): its rule's treatment and its API's mode. An ignored divergence raises
/// no alert and no pull request; the others raise an alert unless the mode is « PR only », and their pull request comes
/// as the mode says. Foundry never fails a pipeline: a follow-up is an alert, a pull request proposed, or nothing.
/// </summary>
public sealed record DivergenceFollowUp(RuleTreatment Treatment, DivergenceMode Mode)
{
    /// <summary>Whether the divergence raises an alert.</summary>
    public bool Alerts() => Treatment != RuleTreatment.Ignore && Mode.Timing() != PullRequestTiming.Only;

    /// <summary>When its pull request comes: never for an ignored divergence.</summary>
    public PullRequestTiming PullRequest() => Treatment == RuleTreatment.Ignore ? PullRequestTiming.None : Mode.Timing();

    /// <summary>Whether it waits for a person's decision: its treatment requires one and nobody judged it.</summary>
    public bool AwaitsDecision(DivergenceChoice? choice) => Treatment == RuleTreatment.RequireDecision && choice is null;

    /// <summary>
    /// Whether the traffic goes into the contract there: a person judged the contract outdated, or nobody judged it and
    /// the mode proposes the pull request without a judgement. Never when it is ignored or its implementation judged
    /// suspect.
    /// </summary>
    public bool Departs(DivergenceChoice? choice) =>
        PullRequest() != PullRequestTiming.None
        && (choice is { } judged ? judged == DivergenceChoice.ContractOutdated : PullRequest().PresumesOutdated());
}
