using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The async reads of <see cref="IGraphQlTrafficSources"/>, held as functions so that no port is held, as in <see cref="TrafficReads"/>:
/// the schemas of the team space, those of its repository first, an API in both sources being one API. Reads only.
/// </summary>
internal sealed record GraphQlTrafficReads(
    Func<CancellationToken, ValueTask<IReadOnlyList<OwnedApi>>> Served,
    Func<ApiIdentity, CancellationToken, ValueTask<ContractDocument?>> SchemaOf,
    Func<ContractDocument, CancellationToken, ValueTask<GraphQlContract?>> Read)
{
    internal static GraphQlTrafficReads Of(IGraphQlTrafficSources sources) => new(sources.ServedApisAsync, sources.SchemaOfAsync, sources.ReadAsync);

    /// <summary>The GraphQL APIs among the contracts of the team space no REST reader reads, and among those Microcks serves.</summary>
    internal async ValueTask<GraphQlTraffic> TrafficAsync(
        TeamSpaceId teamSpaceId, TeamRestContracts.Read contracts, IReadOnlyList<MappedFlows.MappedFlow> mapped, CancellationToken cancellationToken)
    {
        var (imported, labels) = await InMicrocksAsync(teamSpaceId, contracts.Hidden, cancellationToken);
        IReadOnlyList<GraphQlTraffic.Api> apis =
            [.. (await InRepositoryAsync(contracts, cancellationToken)).Concat(imported).DistinctBy(api => api.Contract.Api)];
        return new GraphQlTraffic(apis, TrafficFlows.TableOf(teamSpaceId, apis.Select(api => (api.Contract.Api, api.Owner)), labels, mapped));
    }

    private async ValueTask<List<GraphQlTraffic.Api>> InRepositoryAsync(TeamRestContracts.Read contracts, CancellationToken cancellationToken)
    {
        var apis = new List<GraphQlTraffic.Api>();
        foreach (var other in contracts.Others)
        {
            var document = new ContractDocument(other.Artifact, other.Content);
            if (await Read(document, cancellationToken) is { } schema)
            {
                apis.Add(new GraphQlTraffic.Api(other.Source, contracts.Assigned.OwnerOf(schema.Api.Name, other.Owner), document, schema));
            }
        }

        return apis;
    }

    /// <summary>
    /// The APIs of the team Microcks serves, and the labels of every one but those private to others (A5.3); none while it does not answer: the contracts already name it
    /// as a source that did not. The schema of another team is not even read.
    /// </summary>
    private async ValueTask<(List<GraphQlTraffic.Api> Apis, Dictionary<ApiIdentity, IReadOnlyList<string>> Labels)> InMicrocksAsync(
        TeamSpaceId teamSpaceId, IReadOnlySet<ApiName> hidden, CancellationToken cancellationToken)
    {
        try
        {
            var apis = new List<GraphQlTraffic.Api>();
            var labels = new Dictionary<ApiIdentity, IReadOnlyList<string>>();
            foreach (var api in (await Served(cancellationToken)).Where(api => api.Protocol == ImportedApiProtocol.GraphQl))
            {
                if (api.Owner.Admits(teamSpaceId) || !hidden.Contains(api.Api.Name))
                {
                    labels[api.Api] = api.Labels;
                }

                if (api.Owner.Admits(teamSpaceId) && await SchemaOf(api.Api, cancellationToken) is { } document && await Read(document, cancellationToken) is { } schema)
                {
                    apis.Add(new GraphQlTraffic.Api(TeamContract.Microcks, api.Owner, document, schema));
                }
            }

            return (apis, labels);
        }
        catch (MicrocksUnavailableException)
        {
            return ([], []);
        }
    }
}
