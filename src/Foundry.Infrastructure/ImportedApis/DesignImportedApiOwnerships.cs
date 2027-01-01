using Foundry.Application.Design.Published;
using Foundry.Application.ImportedApis;
using Foundry.Application.Design;

namespace Foundry.Infrastructure.ImportedApis;

/// <summary>
/// Adapter of <see cref="IImportedApiOwnerships"/>: asks Test design's published <see cref="IDesignOwnedApis"/> and translates
/// its plain records into the listing's own. Microcks not answering is the listing's own
/// <see cref="ImportedApisUnavailableException"/>. Owns no rule.
/// </summary>
internal sealed class DesignImportedApiOwnerships(IDesignOwnedApis owned) : IImportedApiOwnerships
{
    public async ValueTask<IReadOnlyList<ImportedApiOwnership>> ImportedAsync(ImportedApiKinds kinds, CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await AskedAsync(kinds, cancellationToken)).Select(api =>
                new ImportedApiOwnership(api.Api, api.Owner, api.Labels)
                {
                    Events = api.Protocol == PublishedApiProtocol.Events,
                    GraphQl = api.Protocol == PublishedApiProtocol.GraphQl,
                    Grpc = api.Protocol == PublishedApiProtocol.Grpc,
                })];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new ImportedApisUnavailableException(unavailable);
        }
    }

    private async ValueTask<IEnumerable<PublishedOwnedApi>> AskedAsync(ImportedApiKinds kinds, CancellationToken cancellationToken) =>
        kinds == ImportedApiKinds.Rest
            ? await owned.ImportedAsync(cancellationToken)
            : (await owned.ServedAsync(cancellationToken)).Where(api => kinds.HasFlag(KindOf(api.Protocol)));

    /// <summary>The kind an API is listed under.</summary>
    private static ImportedApiKinds KindOf(PublishedApiProtocol protocol) => protocol switch
    {
        PublishedApiProtocol.Events => ImportedApiKinds.Events,
        PublishedApiProtocol.GraphQl => ImportedApiKinds.GraphQl,
        PublishedApiProtocol.Grpc => ImportedApiKinds.Grpc,
        _ => ImportedApiKinds.Rest,
    };
}
