using System.Globalization;
using System.IO.Enumeration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The files of the repository <c>foundry client generate</c> runs in, read for their footprint (EP-004-S09 Q4): every file
/// under the root, hidden ones and <c>.git/</c> included, marked by its size and the time it was last written, read from the
/// listing of its folder alone, without opening it. A link to a folder is not followed.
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
        var files = new FileSystemEnumerable<KeyValuePair<string, string>>(
            root,
            (ref FileSystemEntry entry) => KeyValuePair.Create(
                Path.GetRelativePath(root, entry.ToFullPath()).Replace('\\', '/'),
                entry.Length.ToString(CultureInfo.InvariantCulture) + "@" + entry.LastWriteTimeUtc.UtcTicks.ToString(CultureInfo.InvariantCulture)),
            Everything)
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) => !entry.IsDirectory,
            ShouldRecursePredicate = (ref FileSystemEntry entry) => (entry.Attributes & FileAttributes.ReparsePoint) == 0,
        };
        return new RepositoryFootprint(files.ToDictionary(StringComparer.Ordinal));
    }
}
