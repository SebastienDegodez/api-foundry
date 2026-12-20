using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the decisions on the visibility of an API, as its owner team recorded them (A5.2), as its page reads them.</summary>
public interface IKeptVisibilitiesGateway
{
    /// <summary>The decisions of this API, in the order they were recorded; none before the first one.</summary>
    Task<VisibilityDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The APIs whose last decision made them private.</summary>
    Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken);
}
