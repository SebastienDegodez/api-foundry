using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The name of a skill or an agent of the company or of a team (E4.1): <c>payments-iban-rules</c>. Lower-case letters
/// and digits in words joined by single <c>-</c>, at most 64 characters, as the Agent Skills format names a skill: an
/// untrusted name is never taken for a skill.
/// </summary>
public sealed partial record SkillName
{
    /// <summary>The reason given when a text is no skill name.</summary>
    public const string NotASkillName = "not-a-skill-name";

    private const int Longest = 64;

    public SkillName(string value)
    {
        Value = Fits(value) ? value : throw new ArgumentException(NotASkillName, nameof(value));
    }

    public string Value { get; }

    /// <summary>The skill of this name; none for a name out of shape or bounds.</summary>
    public static SkillName? Named(string? value) => Fits(value) ? new SkillName(value!) : null;

    private static bool Fits(string? value) => value is not null && value.Length <= Longest && Shape().IsMatch(value);

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z")]
    private static partial Regex Shape();
}
