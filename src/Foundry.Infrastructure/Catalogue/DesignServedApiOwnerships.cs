using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IServedApiOwnerships"/>: asks Test design's published <see cref="IDesignOwnedApis"/> and translates
/// its plain records into the catalogue's own (the protocol into <see cref="ApiProtocol"/>). Microcks not answering is the
/// catalogue's own <see cref="CatalogueMicrocksUnavailableException"/>. Owns no rule.
/// </summary>
internal sealed class DesignServedApiOwnerships(IDesignOwnedApis owned) : IServedApiOwnerships
{
    public async ValueTask<IReadOnlyList<ServedApiOwnership>> ServedAsync(CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await owned.ServedAsync(cancellationToken)).Select(Served)];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new CatalogueMicrocksUnavailableException(unavailable);
        }
    }

    private static ServedApiOwnership Served(PublishedOwnedApi api) =>
        new(api.Api, api.Owner, ProtocolOf(api.Protocol), api.ImportedAt, api.BoundRepositories)
        {
            Importers = new ImportingRepositories(new ValueList<RepositoryName>(api.ReadRepositories), new ValueList<RepositoryName>(api.UnlinkedRepositories)),
        };

    private static ApiProtocol ProtocolOf(PublishedApiProtocol protocol) => protocol switch
    {
        PublishedApiProtocol.Events => ApiProtocol.Events,
        PublishedApiProtocol.GraphQl => ApiProtocol.GraphQl,
        PublishedApiProtocol.Grpc => ApiProtocol.Grpc,
        _ => ApiProtocol.Rest,
    };
}
