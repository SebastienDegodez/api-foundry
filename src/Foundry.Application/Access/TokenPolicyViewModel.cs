using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// What the instance allows its personal tokens (A6.2): whether they are open, the days a new one lasts at most, and the permissions allowed, from
/// the weakest to the strongest (<c>reading</c>, <c>generation</c>, <c>proposal</c>, <c>administration</c>).
/// </summary>
public sealed record TokenPolicyViewModel(bool Open, int LongestDays, IReadOnlyList<string> Permissions)
{
    internal static TokenPolicyViewModel Of(TokenPolicy policy) =>
        new(policy.IsOpen, policy.Bounds.Longest.Days, [.. policy.Bounds.Permissions().Select(PersonalTokenPermissions.TextOf)]);
}
