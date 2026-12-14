using Foundry.UnitTest.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.TrafficDeduplication;

/// <summary>
/// Test design's traffic candidates wired as the composition root wires them: the team's contracts from
/// <c>ListTeamContracts</c> over the in-memory sources, read by the in-memory contract reader, the exchanges from
/// <c>ListObservedExchanges</c>, no traffic mapping and no path decision.
/// </summary>
internal static class TrafficProposalWiring
{
    public static ITrafficDesignSources Sources<TTraffic>(InMemoryContracts contracts, InMemoryContractReader contractReader, TTraffic traffic)
        where TTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
    {
        var ownership = new OwnedApis(contracts, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(contracts)), new InMemoryContractReader());
        var teamContracts = new TeamContractSourcesReader(
            ownership, contracts, new TeamDeclaredContractFiles(new TeamSpaceContracts(contracts)), contracts, contracts, contracts);
        return new TrafficDesignSourceReader(
            teamContracts,
            contractReader,
            contracts,
            new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings())),
            new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic)),
            new NoPathDecisions());
    }

    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => TrafficMappings.None();
    }
}
