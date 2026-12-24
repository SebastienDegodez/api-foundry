namespace Foundry.Domain.Access;

/// <summary>Why a group or a person has a right on an API: their role in the team space, or the decision that gave them a stronger one on this API.</summary>
public sealed record ExplainedRight(RoleHolder Holder, RightOrigin Origin)
{
    /// <summary>The right they have: the stronger of the two.</summary>
    public ApiRight Right => Origin.Strongest();
}
