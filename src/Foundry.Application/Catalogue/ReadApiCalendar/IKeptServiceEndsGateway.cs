using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the dates until which the versions of an API stay served, as its owner team announced them (FR-305), as the calendar reads them.</summary>
public interface IKeptServiceEndsGateway
{
    /// <summary>The announcements of this API, in the order they were recorded; none before the first one.</summary>
    Task<ServiceEndAnnouncements> ReadAsync(ApiName api, CancellationToken cancellationToken);
}
