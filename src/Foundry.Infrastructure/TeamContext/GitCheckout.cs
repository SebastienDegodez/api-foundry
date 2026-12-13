using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The commit a folder's git checkout is at (E4.1), read from its <c>.git</c> directory without running git: <c>HEAD</c>,
/// then the loose ref it names or its line in <c>packed-refs</c>, or a detached <c>HEAD</c>. Each file is read as untrusted
/// (<see cref="PatientFile"/>): <c>HEAD</c> and a loose ref at most <see cref="LargestRef"/> bytes, <c>packed-refs</c> at
/// most <see cref="LargestPacked"/> bytes; a ref name is <c>refs/</c> then letters, digits, <c>.</c>, <c>_</c>, <c>/</c>
/// and <c>-</c>, without <c>..</c> or <c>//</c>, and its folder's real path stays in <c>.git</c>. A folder that is no
/// checkout, a <c>.git</c> file (a linked worktree) or link, or anything unreadable gives no commit.
/// </summary>
internal static partial class GitCheckout
{
    internal const int LargestRef = 1024;
    internal const int LargestPacked = 1024 * 1024;

    private const string RefPrefix = "ref: ";

    /// <summary>The version the folder's checkout is at; none as the class says.</summary>
    public static SkillVersion HeadOf(string folder)
    {
        var git = new DirectoryInfo(Path.Combine(folder, ".git"));
        if (git.LinkTarget is not null || !git.Exists)
        {
            return SkillVersion.None();
        }

        return SkillVersion.AtCommit(PatientFile.Text(Path.Combine(git.FullName, "HEAD"), LargestRef)?.Trim() is { } head
            ? CommitOf(git.FullName, head)
            : null);
    }

    private static string? CommitOf(string git, string head)
    {
        if (!head.StartsWith(RefPrefix, StringComparison.Ordinal))
        {
            return head;
        }

        var reference = head[RefPrefix.Length..].Trim();
        if (!RefName().IsMatch(reference) || reference.Contains("..", StringComparison.Ordinal) || reference.Contains("//", StringComparison.Ordinal))
        {
            return null;
        }

        return Loose(git, reference) ?? Packed(git, reference);
    }

    private static string? Loose(string git, string reference)
    {
        var file = Path.Combine(git, reference);
        return Inside(git, file) ? PatientFile.Text(file, LargestRef)?.Trim() : null;
    }

    private static string? Packed(string git, string reference) =>
        PatientFile.Text(Path.Combine(git, "packed-refs"), LargestPacked)?
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.EndsWith(" " + reference, StringComparison.Ordinal))
            .Select(line => line[..line.IndexOf(' ', StringComparison.Ordinal)])
            .FirstOrDefault();

    /// <summary>Whether the file's folder exists and its real path lies in <c>.git</c>'s.</summary>
    private static bool Inside(string git, string file)
    {
        try
        {
            return Path.GetDirectoryName(file) is { } folder && Directory.Exists(folder)
                && TeamFiles.StartsWith(TeamFiles.RealPath(folder), TeamFiles.RealPath(git));
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    [GeneratedRegex(@"\Arefs/[A-Za-z0-9._/-]{1,200}\z")]
    private static partial Regex RefName();
}
