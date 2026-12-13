using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The version a skill was read at (E4.1, §11 Audit): the commit its folder's checkout is at, 40 or 64 hexadecimal
/// characters; none when the folder is no checkout. Cited by its first 7 characters.
/// </summary>
public sealed partial record SkillVersion
{
    private const int CitedLength = 7;

    public SkillVersion(string? commit)
    {
        Commit = commit is not null && CommitName().IsMatch(commit) ? commit : null;
    }

    /// <summary>The commit, when the text given was a commit's name.</summary>
    public string? Commit { get; }

    /// <summary>The version of a folder that is no checkout.</summary>
    public static SkillVersion None() => new((string?)null);

    /// <summary>The version of this commit; none when it is not a commit's name.</summary>
    public static SkillVersion AtCommit(string? commit) => new(commit);

    /// <summary>The commit as a citation names it: <c>a41f9c2</c>.</summary>
    public string? Cited() => Commit?[..CitedLength];

    [GeneratedRegex(@"\A(?:[0-9a-f]{40}|[0-9a-f]{64})\z")]
    private static partial Regex CommitName();
}
