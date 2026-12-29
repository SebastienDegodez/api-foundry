using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: where the pass of the catalogue keeps the guides of each API.</summary>
public interface IApiGuidesStoreGateway : IKeptApiGuidesGateway
{
    /// <summary>Keeps these guides, with the APIs that share them, in place of those kept before for the API.</summary>
    Task WriteAsync(ApiName api, FolderGuides guides, CancellationToken cancellationToken);
}
