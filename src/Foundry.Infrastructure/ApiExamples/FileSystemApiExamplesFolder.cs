using Foundry.Application.PipelineGeneration;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// Reads the <c>.yaml</c> and <c>.yml</c> files of the folder of an API's examples file, in path order, from the file
/// system; a folder that does not exist yet has none.
/// </summary>
public sealed class FileSystemApiExamplesFolder : IApiExamplesFolderGateway
{
    public async Task<IReadOnlyList<FolderFile>> ReadAsync(string file, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(file))!;
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var paths = Directory.EnumerateFiles(directory, "*.yaml").Concat(Directory.EnumerateFiles(directory, "*.yml")).Order(StringComparer.Ordinal);
        var files = new List<FolderFile>();
        foreach (var path in paths)
        {
            files.Add(new FolderFile(path, await File.ReadAllTextAsync(path, cancellationToken)));
        }

        return files;
    }
}
