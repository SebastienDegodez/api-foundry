using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the guides of each API the last pass of the catalogue kept, as the portal reads them; the portal never reads a repository.</summary>
public interface IKeptApiGuidesGateway
{
    /// <summary>The guides kept of this API, with the APIs that share them; none before a pass kept some.</summary>
    Task<FolderGuides> OfAsync(ApiName api, CancellationToken cancellationToken);
}
