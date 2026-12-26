using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: an administrator of the instance changes what it allows its personal tokens (A6.2).</summary>
public sealed record DecideTokenPolicyCommand(RoleDecisionId Id, TypedTokenPolicy Typed);

/// <summary>What an administrator typed: whether the tokens are open, the days of the longest one, the strongest permission. None leaves what holds.</summary>
public sealed record TypedTokenPolicy(bool? Open, int? LongestDays, string? StrongestPermission)
{
    /// <summary>The change, once read; refused with <see cref="TokenDurationRefusedException"/> or <see cref="TokenPermissionUnreadableException"/>.</summary>
    internal TokenPolicyChange Read() => new(Open, new TokenBoundsChange(
        LongestDays is null ? null : TokenDuration.OfDays(LongestDays),
        StrongestPermission is null ? null : PersonalTokenPermissions.Read(StrongestPermission) ?? throw new TokenPermissionUnreadableException()));
}
