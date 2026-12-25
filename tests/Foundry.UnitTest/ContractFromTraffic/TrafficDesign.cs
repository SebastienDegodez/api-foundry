using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.GeneratedDocuments;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PathPatternDecisions;

namespace Foundry.UnitTest.ContractFromTraffic;

/// <summary>
/// Test design's use cases on the traffic of a team space, wired as the composition root wires them: the exchanges from
/// <c>ListObservedExchanges</c> over the in-memory <see cref="OrdersTraffic"/>, the team's contracts from
/// <c>ListTeamContracts</c> over the in-memory Microcks (<see cref="CorrectionSources"/>), the path patterns confirmed in the
/// in-memory <see cref="InMemoryPathDecisions"/>, no traffic mapping, and the document written by the real
/// <see cref="YamlGeneratedDocuments"/>. Built again over the same stores, it is Foundry started again.
/// </summary>
internal sealed class TrafficDesign
{
    /// <summary>Over that traffic, with no contract in Microcks and no path pattern confirmed yet.</summary>
    public TrafficDesign(OrdersTraffic traffic)
        : this(traffic, new CorrectionSources(), new InMemoryContractReader(), new InMemoryPathDecisions())
    {
    }

    public TrafficDesign(OrdersTraffic traffic, CorrectionSources sources, InMemoryContractReader contractReader, InMemoryPathDecisions patterns)
    {
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing),
            sources,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)),
            sources,
            sources,
            sources);
        var pathPatterns = new PathPatternSourceReader(teamContracts, contractReader, observedExchanges, new TeamDictionaryFiles(new TeamSpaceSettings(patterns, new NoTeamAiChoices())));
        var mappings = new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings()));
        var divergences = new TrafficDesignSourceReader(teamContracts, contractReader, sources, mappings, observedExchanges, patterns);
        Confirm = new ConfirmPathPatternUseCase(pathPatterns, patterns, patterns, SignedInUser.MemberOf("payments-team", "orders-team"));
        Consolidate = new TrafficContractConsolidation(new TrafficContractsOfDesign(divergences, pathPatterns, new YamlGeneratedDocuments()));
        BindFlows = new BindTrafficFlowsUseCase(teamContracts, contractReader, sources, mappings, observedExchanges);
    }

    public ConfirmPathPatternUseCase Confirm { get; }

    public ITrafficContractConsolidation Consolidate { get; }

    public BindTrafficFlowsUseCase BindFlows { get; }

    /// <summary>A team without <c>.foundry/mappings.yaml</c>: every flow is bound by its service name or a label, or unmatched.</summary>
    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<TrafficMappings>(TrafficMappings.None());
    }
}
