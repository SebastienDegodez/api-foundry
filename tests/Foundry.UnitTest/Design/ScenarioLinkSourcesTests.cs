using Foundry.UnitTest.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Design;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The team's mappings as Test design reads them (story #18): a reference the team wrote without <c>feature#scenario</c>
/// names no scenario, links nothing and leaves the other references working.
/// </summary>
public sealed class ScenarioLinkSourcesTests
{
    private static readonly TeamSpaceId Team = new("qa-team");
    private static readonly OperationKey Order = new("POST /orders");
    private const string Feature = "features/pastry.feature";

    [Fact]
    public async Task AReferenceWrittenWithoutFeatureAndScenarioLinksNothingAndTheOthersStillLink()
    {
        var ordering = Scenario.Of(Feature, "Commander un éclair", [], [], ScenarioRows.None());
        var links = new TraceScenariosUseCase(
            new PastryContract(Contract()),
            new ScenarioLinkSourcesReader(
                new TeamGherkinMappings(new TeamSpaceMappings(new Mappings(new GherkinMappings(
                    [
                        new GherkinMapping("commander-un-eclair", Order),
                        new GherkinMapping(Feature + "#", Order),
                        new GherkinMapping(Feature + "#commander-un-eclair", Order),
                    ],
                    [])), new NoTeamTrafficMappings())),
                new Reader(ordering)));

        var coverage = await links.TraceAsync(new TraceScenariosQuery(Team, new ContractDocument("pastry-orders.yaml", "openapi"), [new FeatureDocument(Feature, "Feature: Pâtisseries")]), TestContext.Current.CancellationToken);

        Assert.Equal([LinkOrigin.Reference], coverage.Links.Select(link => link.Origin()).ToList());
        Assert.Empty(coverage.OrphanReferences());
        Assert.Empty(coverage.UncoveredScenarios());
    }

    private static RestContract Contract() =>
        new(
            ApiIdentity.Of("Pastry Orders", "1.0"),
            new ContractPaths(
                new ContractOperations(
                [
                    new ContractOperation(
                        Order,
                        new OperationSpecification(new RequestSpecification(ParameterSpecifications.None(), null), new ResponseSpecifications([]))),
                ]),
                new UnresolvedReferences([])));

    private sealed class Mappings(GherkinMappings mappings) : ITeamMappingsGateway
    {
        public ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Gherkin(teamSpaceId));

        public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => mappings;
    }

    private sealed class Reader(Scenario scenario) : IScenarioReaderGateway
    {

        public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => ValueTask.FromResult(Read(feature));
        public IReadOnlyList<Scenario> Read(FeatureDocument feature) => [scenario];
    }

    private sealed class PastryContract(RestContract contract) : IContractReaderGateway
    {

        public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => ValueTask.FromResult(Read(document));
        public RestContract Read(ContractDocument document) => contract;
    }
}
