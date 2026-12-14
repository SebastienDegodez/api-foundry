using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>Reads the APIMetadata files of the folder an API's examples are written to.</summary>
public sealed class YamlApiMetadataFolder(string directory) : IApiMetadataFolderGateway
{
    public ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new ApiMetadataFolder([], [directory]));
}
