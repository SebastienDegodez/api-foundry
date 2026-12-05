namespace Foundry.Domain.Contract;

/// <summary>
/// The ruleset an audit ran (E1.9, E1.18): its identity (<c>foundry v1</c>, <c>payments-team v3</c>) and the rules the
/// team disabled in it.
/// </summary>
public sealed record AuditedRuleset(RuleIdentity Identity, DisabledRules Disabled)
{
    /// <summary>The ruleset as a report cites it: <c>payments-team v3</c>.</summary>
    public string Text() => Identity.Text();
}
