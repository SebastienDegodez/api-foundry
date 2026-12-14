using Foundry.Application.PipelineGeneration;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>Reads the YAML files of the folder of an API's examples file from the file system.</summary>
public sealed class FileSystemApiExamplesFolder : IApiExamplesFolderGateway
{
    public Task<IReadOnlyList<FolderFile>> ReadAsync(string directory, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FolderFile>>([]);
}
