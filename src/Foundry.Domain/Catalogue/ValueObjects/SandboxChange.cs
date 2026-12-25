using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a pull request changes in the sandbox repository (FR-604): the files it writes, each with its content, and those it
/// removes. Two changes are the same when they write and remove the same, whoever proposed them: it is by what it changes, not
/// by its author, that Foundry knows a pull request as its own.
/// </summary>
public sealed record SandboxChange(ValueList<SandboxFile> Written, ValueList<string> Removed)
{
    /// <summary>
    /// The most mocks one pull request writes: the next ones come in the next, so that neither the forge nor its reader meets
    /// hundreds of files at once.
    /// </summary>
    public const int MostMocks = 20;

    /// <summary>The most files one pull request removes, below what a forge tells of the files of one.</summary>
    public const int MostRemovals = 200;

    public bool IsEmpty => Written.Count == 0 && Removed.Count == 0;

    /// <summary>The first removals and the files of the first mocks it writes: what one pull request proposes.</summary>
    public SandboxChange First()
    {
        var folders = Written.Select(FolderOf).Distinct().Take(MostMocks).ToHashSet(StringComparer.Ordinal);
        return new SandboxChange(Written.Where(file => folders.Contains(FolderOf(file))).ToValueList(), Removed.Take(MostRemovals).ToValueList());
    }

    /// <summary>Whether this other change writes and removes the same.</summary>
    public bool IsThatOf(SandboxChange other) =>
        Written.ToHashSet().SetEquals(other.Written) && Removed.ToHashSet(StringComparer.Ordinal).SetEquals(other.Removed);

    private static string FolderOf(SandboxFile file) => file.Path[..file.Path.LastIndexOf('/')];
}
