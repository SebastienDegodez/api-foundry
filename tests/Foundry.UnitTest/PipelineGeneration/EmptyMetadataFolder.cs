using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PipelineGeneration;

/// <summary>The folder of an API that holds no APIMetadata file.</summary>
internal sealed class EmptyMetadataFolder : IApiMetadataFolderGateway
{
    public ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new ApiMetadataFolder([], []));
}
