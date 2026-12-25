using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The files of the default branch of the sandbox repository (FR-604). The mock of a company holds the
/// folder of its name under <c>mocks/</c>; Foundry writes there, in <c>.github/</c>, and nowhere else.
/// </summary>
public sealed class SandboxTree : IEnumerable<SandboxFile>
{
    /// <summary>The folder of the mocks.</summary>
    public const string Mocks = "mocks/";

    private static readonly string[] Starters = ["README", "LICENSE", "LICENCE", ".gitignore", ".gitattributes", "CODEOWNERS"];

    private readonly SortedDictionary<string, BlobId> files;

    private SandboxTree(IEnumerable<SandboxFile> files)
    {
        this.files = new SortedDictionary<string, BlobId>(files.ToDictionary(file => file.Path, file => file.Blob, StringComparer.Ordinal), StringComparer.Ordinal);
    }

    /// <summary>A repository without a file.</summary>
    public static SandboxTree Empty { get; } = new([]);

    public static SandboxTree Of(IEnumerable<SandboxFile> files) => new(files);

    /// <summary>The folder of the mock of this name.</summary>
    public static string FolderOf(string mock) => Mocks + mock + "/";

    /// <summary>The name of the mock whose folder holds the file at this path.</summary>
    public static string MockOf(string path) => path.Split('/')[1];

    /// <summary>Whether it has a file at this path, whatever it holds.</summary>
    public bool Has(string path) => files.ContainsKey(path);

    /// <summary>What it holds at this path; none without a file there.</summary>
    public BlobId? At(string path) => files.GetValueOrDefault(path);

    /// <summary>Whether it holds each of these files as it is.</summary>
    public bool Holds(IEnumerable<SandboxFile> wanted) => wanted.All(file => files.GetValueOrDefault(file.Path) == file.Blob);

    /// <summary>
    /// The folders at the root, or the files, that are neither those of a repository just created nor those Foundry writes: a
    /// repository that holds any is no sandbox repository.
    /// </summary>
    public IReadOnlyList<string> Foreign() =>
        [.. files.Keys.Where(path => !IsStarter(path) && !IsFoundrys(path)).Select(path => path.Split('/')[0]).Distinct()];

    /// <summary>What to write and to remove so that the mocks are these alone, those <paramref name="held"/> left as they are.</summary>
    public SandboxChange ChangeTo(IReadOnlyCollection<SandboxFile> wanted, IReadOnlySet<PartnerMockName> held)
    {
        var expected = wanted.Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        var left = held.Select(mock => FolderOf(mock.Value)).ToList();
        return new SandboxChange(
            wanted.Where(file => files.GetValueOrDefault(file.Path) != file.Blob).ToValueList(),
            files.Keys.Where(path => IsMock(path) && !expected.Contains(path) && !left.Any(folder => path.StartsWith(folder, StringComparison.Ordinal))).ToValueList());
    }

    /// <summary>This change, and the removal of all it has of these mocks.</summary>
    public SandboxChange Without(SandboxChange change, IReadOnlySet<string> mocks) =>
        change with { Removed = change.Removed.Concat(files.Keys.Where(path => IsMock(path) && mocks.Contains(MockOf(path)))).Distinct().ToValueList() };

    public IEnumerator<SandboxFile> GetEnumerator() => files.Select(file => new SandboxFile(file.Key, file.Value)).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool IsMock(string path) => path.StartsWith(Mocks, StringComparison.Ordinal);

    private static bool IsFoundrys(string path) => IsMock(path) || path.StartsWith(".github/", StringComparison.Ordinal);

    private static bool IsStarter(string path) =>
        !path.Contains('/', StringComparison.Ordinal) && Starters.Any(starter => path.StartsWith(starter, StringComparison.OrdinalIgnoreCase));
}
