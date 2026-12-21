using System.Globalization;
using System.IO.Enumeration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The files of the repository <c>foundry client generate</c> runs in, read for their footprint (EP-004-S09 Q4): every file
/// under the root, hidden ones included, marked by its size and the time it was last written, read from the listing of its
/// folder alone, without opening it. A link, to a file or to a folder, is marked by its target and not followed. Of
/// <c>.git/</c>, only what git runs or obeys is read, <c>hooks/</c>, <c>info/</c> and <c>config</c>: the rest (its index, its
/// objects) is written again by a mere <c>git status</c>, of an editor for instance, while Kiota runs.
/// </summary>
internal static class RepositoryFiles
{
    private static readonly EnumerationOptions Everything = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.None,
        IgnoreInaccessible = true,
    };

    public static RepositoryFootprint FootprintOf(string repository)
    {
        var root = Path.GetFullPath(repository);
        var files = new FileSystemEnumerable<KeyValuePair<RepositoryPath, FileMark>>(
            root,
            (ref FileSystemEntry entry) => KeyValuePair.Create(
                new RepositoryPath(Path.GetRelativePath(root, entry.ToFullPath()).Replace('\\', '/')),
                new FileMark(TargetOf(ref entry) ?? Written(ref entry))),
            Everything)
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) => Watched(ref entry) && (!entry.IsDirectory || IsLink(ref entry)),
            ShouldRecursePredicate = (ref FileSystemEntry entry) => Watched(ref entry) && !IsLink(ref entry),
        };
        return new RepositoryFootprint(files.ToDictionary());
    }

    private static bool Watched(ref FileSystemEntry entry) =>
        Path.GetFileName(entry.Directory) is not ".git" || entry.FileName is "hooks" or "info" or "config";

    private static bool IsLink(ref FileSystemEntry entry) => (entry.Attributes & FileAttributes.ReparsePoint) != 0;

    private static string? TargetOf(ref FileSystemEntry entry) =>
        IsLink(ref entry) && entry.ToFileSystemInfo().LinkTarget is { } target ? "-> " + target : null;

    private static string Written(ref FileSystemEntry entry) =>
        entry.Length.ToString(CultureInfo.InvariantCulture) + "@" + entry.LastWriteTimeUtc.UtcTicks.ToString(CultureInfo.InvariantCulture);
}
