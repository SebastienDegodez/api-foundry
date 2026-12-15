using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Writes the dispatchers of an API as an APIMetadata file of Microcks (#626).</summary>
public interface IApiMetadataWriterGateway
{
    ValueTask<string> WriteAsync(ApiIdentity api, IReadOnlyList<OperationDispatcher> dispatchers, CancellationToken cancellationToken);
}
