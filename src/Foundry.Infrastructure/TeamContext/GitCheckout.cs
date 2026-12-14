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

    /// <summary>The async twin of <see cref="HeadOf"/>: the same version, the files read without blocking.</summary>
    public static async ValueTask<SkillVersion> HeadOfAsync(string folder, CancellationToken cancellationToken)
    {
        var git = new DirectoryInfo(Path.Combine(folder, ".git"));
        if (git.LinkTarget is not null || !git.Exists)
        {
            return SkillVersion.None();
        }

        var head = (await PatientFile.TextAsync(Path.Combine(git.FullName, "HEAD"), LargestRef, cancellationToken))?.Trim();
        return SkillVersion.AtCommit(head is null ? null : await CommitOfAsync(git.FullName, head, cancellationToken));
    }

    private static string? CommitOf(string git, string head)
    {
        if (!head.StartsWith(RefPrefix, StringComparison.Ordinal))
        {
            return head;
        }

        return ReferenceOf(head) is { } reference ? Loose(git, reference) ?? Packed(git, reference) : null;
    }

    /// <summary>The async twin of <see cref="CommitOf"/>: the same commit, the reference files read without blocking.</summary>
    private static async Task<string?> CommitOfAsync(string git, string head, CancellationToken cancellationToken)
    {
        if (!head.StartsWith(RefPrefix, StringComparison.Ordinal))
        {
            return head;
        }

        return ReferenceOf(head) is { } reference
            ? await LooseAsync(git, reference, cancellationToken) ?? await PackedAsync(git, reference, cancellationToken)
            : null;
    }

    /// <summary>The reference a symbolic HEAD names, when it is a well-formed one under <c>refs/</c>; none otherwise.</summary>
    private static string? ReferenceOf(string head)
    {
        var reference = head[RefPrefix.Length..].Trim();
        return !RefName().IsMatch(reference) || reference.Contains("..", StringComparison.Ordinal) || reference.Contains("//", StringComparison.Ordinal)
            ? null
            : reference;
    }

    private static string? Loose(string git, string reference)
    {
        var file = Path.Combine(git, reference);
        return Inside(git, file) ? PatientFile.Text(file, LargestRef)?.Trim() : null;
    }

    private static async Task<string?> LooseAsync(string git, string reference, CancellationToken cancellationToken)
    {
        var file = Path.Combine(git, reference);
        return Inside(git, file) ? (await PatientFile.TextAsync(file, LargestRef, cancellationToken))?.Trim() : null;
    }

    private static string? Packed(string git, string reference) => PackedCommit(PatientFile.Text(Path.Combine(git, "packed-refs"), LargestPacked), reference);

    private static async Task<string?> PackedAsync(string git, string reference, CancellationToken cancellationToken) =>
        PackedCommit(await PatientFile.TextAsync(Path.Combine(git, "packed-refs"), LargestPacked, cancellationToken), reference);

    /// <summary>The commit a packed-refs text gives for this reference; none when it lists none.</summary>
    private static string? PackedCommit(string? packedRefs, string reference) =>
        packedRefs?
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
