using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: where the pass of the catalogue keeps the guides of each API.</summary>
public interface IApiGuidesStoreGateway : IKeptApiGuidesGateway
{
    /// <summary>Keeps these guides in place of those kept before for the API.</summary>
    Task WriteAsync(ApiName api, ApiGuides guides, CancellationToken cancellationToken);
}
