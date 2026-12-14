namespace Foundry.Application.PipelineGeneration;

/// <summary>Port: the YAML files of the folder an API's examples file sits in, as they are on disk.</summary>
public interface IApiExamplesFolderGateway
{
    /// <summary>Each <c>.yaml</c> and <c>.yml</c> file of the folder, by path; none when the folder does not exist.</summary>
    Task<IReadOnlyList<FolderFile>> ReadAsync(string directory, CancellationToken cancellationToken);
}

/// <summary>A file of the folder: its full path and its text.</summary>
public sealed record FolderFile(string Path, string Content);
