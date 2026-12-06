namespace Foundry.Domain.Design;

/// <summary>
/// The decisions a team space took on its divergences, as its journal holds them, the last one on each divergence
/// standing (E2.10, E2.6): a later choice on the same divergence replaces the former, and a rule is ignored for an API
/// while the last choice on one of its divergences is <c>rule-ignored</c>.
/// </summary>
public sealed class DivergenceDecisions
{
    private readonly Dictionary<DivergenceSubject, DivergenceDecided> latest;

    public DivergenceDecisions(IEnumerable<DivergenceDecided> journaled)
    {
        latest = [];
        foreach (DivergenceDecided decided in journaled)
        {
            latest[decided.Verdict.Subject] = decided;
        }
    }

    /// <summary>The decision standing on this divergence, none when nobody decided.</summary>
    public DivergenceDecided? On(DivergenceSubject subject) => latest.GetValueOrDefault(subject);

    /// <summary>Whether this verdict is the choice already standing on its divergence.</summary>
    public bool Repeats(DivergenceVerdict verdict) => On(verdict.Subject)?.Verdict.Equals(verdict) == true;

    /// <summary>Whether a person ignored the rule of this divergence for its API.</summary>
    public bool IgnoresRuleOf(DivergenceSubject subject) =>
        latest.Values.Select(decided => decided.Verdict).Where(verdict => verdict.Choice == DivergenceChoice.RuleIgnored)
            .Select(verdict => verdict.Subject)
            .Any(ignored => ignored.Api.Equals(subject.Api) && ignored.Rule() == subject.Rule());

    /// <summary>
    /// The follow-up of this divergence by the team's handling: ignored when its rule is set so or ignored for its API,
    /// its rule's treatment otherwise, and its API's mode.
    /// </summary>
    public DivergenceFollowUp FollowUp(DivergenceSubject subject, DivergenceHandling handling)
    {
        RuleTreatment treatment = IgnoresRuleOf(subject) ? RuleTreatment.Ignore : handling.Policy.Treatments.Of(subject.Rule());
        return new DivergenceFollowUp(treatment, handling.Modes.Of(subject.Api));
    }
}
