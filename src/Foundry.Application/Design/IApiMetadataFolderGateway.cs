using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Reads the APIMetadata files of the folder the API's examples are written to (#626 AC-07).</summary>
public interface IApiMetadataFolderGateway
{
    ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken);
}
