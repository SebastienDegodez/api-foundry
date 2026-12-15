using Foundry.Application.PipelineGeneration;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Reads the <c>.yaml</c> and <c>.yml</c> files of the folder of an API's examples file, and that file itself whatever its
/// extension, in path order, from the file system; a folder that does not exist yet has none.
/// </summary>
internal sealed class FileSystemApiExamplesFolder : IApiExamplesFolderGateway
{
    public async Task<IReadOnlyList<FolderFile>> ReadAsync(string file, CancellationToken cancellationToken)
    {
        var target = Path.GetFullPath(file);
        var directory = Path.GetDirectoryName(target)!;
        if (!Directory.Exists(directory))
        {
            return [];
        }

        // The API's examples file is read even when the patterns miss it (another extension, another case): the merge
        // would otherwise take it for a new file and replace its lines.
        var paths = Directory.EnumerateFiles(directory, "*.yaml").Concat(Directory.EnumerateFiles(directory, "*.yml"))
            .Concat(File.Exists(target) ? [target] : [])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        var files = new List<FolderFile>();
        foreach (var path in paths)
        {
            files.Add(new FolderFile(path, await File.ReadAllTextAsync(path, cancellationToken)));
        }

        return files;
    }
}
