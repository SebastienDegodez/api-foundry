using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// A group as the identity provider names it (A2.3: <c>GRP-SEC-PAY-0042</c>, <c>acme/payments</c>), compared as written.
/// Foundry imposes no name (principle 1 of the access PRD): only a blank one, a too long one or one holding a control
/// character is none.
/// </summary>
public sealed record GroupName
{
    private const int LongestName = 256;

    private GroupName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>The group this text names, without the spaces around it; none when it names no group.</summary>
    public static GroupName? Named(string? text) => IsGroup(text?.Trim()) ? new GroupName(text!.Trim()) : null;

    /// <summary>The group a team space takes its name from: the people of the team.</summary>
    public static GroupName OfTeam(TeamSpaceId team)
    {
        ArgumentNullException.ThrowIfNull(team);
        return new GroupName(team.Value);
    }

    private static bool IsGroup(string? text) => text is { Length: > 0 and <= LongestName } && !text.Any(char.IsControl);
}
