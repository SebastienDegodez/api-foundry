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

    /// <summary>The names of the mocks it writes, in their order.</summary>
    public IReadOnlyList<string> Mocks() => [.. Written.Select(MockOf).Distinct()];

    /// <summary>The first removals alone: what one pull request removes, beside what the others write.</summary>
    public SandboxChange Removals() => new([], Removed.Take(MostRemovals).ToValueList());

    /// <summary>The first mocks it writes, whole, but these: what one pull request writes together.</summary>
    public SandboxChange WritesBut(IReadOnlySet<string> mocks) => WritesOf(Mocks().Where(mock => !mocks.Contains(mock)).Take(MostMocks).ToHashSet(StringComparer.Ordinal));

    /// <summary>What it writes of this mock alone.</summary>
    public SandboxChange WritesOf(string mock) => WritesOf(new HashSet<string>(StringComparer.Ordinal) { mock });

    /// <summary>Whether this other change writes and removes the same.</summary>
    public bool IsThatOf(SandboxChange other) =>
        Written.ToHashSet().SetEquals(other.Written) && Removed.ToHashSet(StringComparer.Ordinal).SetEquals(other.Removed);

    private SandboxChange WritesOf(HashSet<string> mocks) => new(Written.Where(file => mocks.Contains(MockOf(file))).ToValueList(), []);

    private static string MockOf(SandboxFile file) => SandboxTree.MockOf(file.Path);
}
