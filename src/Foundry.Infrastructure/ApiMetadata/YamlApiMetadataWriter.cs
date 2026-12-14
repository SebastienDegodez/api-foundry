using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ApiMetadata;

/// <summary>Writes the dispatchers of an API as an APIMetadata <c>v1alpha1</c> file of Microcks.</summary>
public sealed class YamlApiMetadataWriter : IApiMetadataWriterGateway
{
    public ValueTask<string> WriteAsync(ApiIdentity api, IReadOnlyList<OperationDispatcher> dispatchers, CancellationToken cancellationToken) =>
        ValueTask.FromResult(string.Empty);
}
