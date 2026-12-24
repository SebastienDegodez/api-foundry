namespace Foundry.Domain.Access;

/// <summary>Why a group or a person has a right on an API: their role in the team space, or the decision that gave them a stronger one on this API.
/// Given to someone without a role of their own, the right counts for whom another holder, one of their groups, opens the team space.</summary>
public sealed record ExplainedRight(RoleHolder Holder, RightOrigin Origin)
{
    /// <summary>The stronger of the two rights.</summary>
    public ApiRight Right => Origin.Strongest();
}
