using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The policy of the personal tokens of the instance (A6.2): the decisions of its administrators, in the order they were recorded. The last one
/// holds.
/// </summary>
public sealed class TokenPolicies
{
    private readonly IReadOnlyList<TokenPolicyDecision> decisions;

    private TokenPolicies(IEnumerable<TokenPolicyDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>What these decisions leave, in the order they were recorded.</summary>
    public static TokenPolicies Of(IEnumerable<TokenPolicyDecision> decisions) => new(decisions);

    /// <summary>The policy that holds now.</summary>
    public TokenPolicy InForce() => decisions.Count == 0 ? TokenPolicy.Undecided : decisions[^1].Policy;

    /// <summary>Every decision, the most recent first.</summary>
    public IReadOnlyList<TokenPolicyDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>The version of the policy that holds now.</summary>
    public SettingVersion Version() => new(decisions.Count);

    /// <summary>The decision this change makes of the policy in force; none when it changes nothing.</summary>
    public TokenPolicyDecision? Decide(TokenPolicyChange change, RoleTrace trace)
    {
        var decided = change.AppliedTo(InForce());
        return decided == InForce() ? null : new TokenPolicyDecision(decided, trace);
    }
}
