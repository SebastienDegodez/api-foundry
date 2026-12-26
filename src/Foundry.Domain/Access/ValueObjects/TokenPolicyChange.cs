namespace Foundry.Domain.Access;

/// <summary>
/// What an administrator changes of the policy of the personal tokens (A6.2), and nothing of the rest: of two administrators at once, one who
/// shortens the tokens never opens again those the other just closed.
/// </summary>
public sealed record TokenPolicyChange(bool? Open, TokenBoundsChange Bounds)
{
    internal TokenPolicy AppliedTo(TokenPolicy policy) => new(Open ?? policy.IsOpen, Bounds.AppliedTo(policy.Bounds));
}

/// <summary>What an administrator changes of the bounds: none leaves the one in force.</summary>
public sealed record TokenBoundsChange(TokenDuration? Longest, TokenAbility? Strongest)
{
    internal TokenBounds AppliedTo(TokenBounds bounds) => new(Longest ?? bounds.Longest, Strongest ?? bounds.Strongest);
}
