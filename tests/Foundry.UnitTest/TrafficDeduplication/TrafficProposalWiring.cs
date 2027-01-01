using Foundry.UnitTest.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.TrafficDeduplication;

/// <summary>
/// Test design's traffic candidates wired as the composition root wires them: the team's contracts from
/// <c>ListTeamContracts</c> over the in-memory sources, read by the in-memory contract reader, the exchanges from
/// <c>ListObservedExchanges</c>, the traffic mappings given or none, and no path decision.
/// </summary>
internal static class TrafficProposalWiring
{
    public static ITrafficDesignSources Sources<TTraffic>(InMemoryContracts contracts, IContractReaderGateway contractReader, TTraffic traffic, ITeamTrafficMappingsGateway? mappings = null)
        where TTraffic : TimeProvider, IExchangeLog, ITrafficSettings
    {
        return new TrafficDesignSourceReader(
            TeamContracts(contracts),
            contractReader,
            contracts,
            new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), mappings ?? new NoTrafficMappings())),
            new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic)),
            new NoPathDecisions());
    }

    /// <summary>The contracts of the team space, as every reader of Test design and the audit takes them.</summary>
    public static IWholeTeamContractSources TeamContracts(InMemoryContracts contracts) => new TeamContractSourcesReader(
        Ownership(contracts), contracts, new TeamDeclaredContractFiles(new TeamSpaceContracts(contracts)), contracts, contracts, contracts);

    /// <summary>The GraphQL side of the same reads, on the APIs the in-memory Microcks serves, with the reader of production.</summary>
    public static IGraphQlTrafficSources GraphQl(InMemoryContracts contracts) =>
        new GraphQlTrafficSourceReader(Ownership(contracts), contracts, new GeneratedContractReader(new OpenApiContractReader()));

    private static OwnedApis Ownership(InMemoryContracts contracts) =>
        new(contracts, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(contracts)), new InMemoryContractReader());

    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<TrafficMappings>(TrafficMappings.None());
    }
}
