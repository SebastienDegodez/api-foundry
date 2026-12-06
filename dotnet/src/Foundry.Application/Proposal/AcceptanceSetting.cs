using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Whether a team space allows automatic acceptance, and the threshold it relies on (E4.3, E1.13): the rule exists only
/// when the team allows it and writes its threshold validly; a threshold nobody wrote rightly decides nothing. Whether
/// it also allows automatic merge counts only while that rule exists.
/// </summary>
public sealed record AcceptanceSetting(bool Allowed, ReviewThreshold Threshold, bool MergeAllowed)
{
    /// <summary>The setting of a team space that allows nothing: the default.</summary>
    public static readonly AcceptanceSetting Denied = new(false, ReviewThreshold.Unset);

    /// <summary>A setting that allows no automatic merge.</summary>
    public AcceptanceSetting(bool allowed, ReviewThreshold threshold)
        : this(allowed, threshold, false)
    {
    }

    /// <summary>
    /// Whether the team also lets Foundry merge the pull request of a proposal its rule accepted whole (E4.3, E1.13):
    /// only while the rule itself exists.
    /// </summary>
    public bool AllowsMerge()
    {
        return MergeAllowed && Rule() is not null;
    }

    /// <summary>The rule the team writes; none when it allows nothing or its threshold is invalid.</summary>
    public AcceptanceRule? Rule()
    {
        return Allowed && Threshold.Valid ? new AcceptanceRule(Threshold.AsDecimal()) : null;
    }
}
