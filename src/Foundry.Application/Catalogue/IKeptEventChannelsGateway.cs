using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the channels of an Events API the last pass of the projection kept beside its operations, and apart from them: the page of a
/// channel, the search and the Markdown of the internal portal read them, never a view written for the partners or the public.
/// </summary>
public interface IKeptEventChannelsGateway
{
    /// <summary>The channels kept for this version of the API; none when none were, or when its operations were kept before the channels were.</summary>
    Task<CatalogueChannels?> ChannelsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
