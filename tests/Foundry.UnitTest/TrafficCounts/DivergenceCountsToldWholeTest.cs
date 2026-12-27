using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// What the catalogue keeps of the divergences counted when a store skips what it cannot read (#981): the numbers stay those of what is
/// read, told as read in part, on every pass until the damage is gone. The counts and the decisions are the real files.
/// </summary>
public sealed class DivergenceCountsToldWholeTest : IDisposable
{
    private static readonly DateTimeOffset Now = PassClock.Now;
    private static readonly ApiIdentity Orders = ApiIdentity.Of("acme-orders", "1.2.0");
    private static readonly TeamSpaceId Team = new("orders-team");

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-counts-");
    private readonly CatalogueSources sources = new();
    private readonly ProjectCatalogueUseCase project;

    public DivergenceCountsToldWholeTest()
    {
        var records = new TrafficRecords(skipped => new FileReplicaTrafficCounts(folder.FullName, skipped), skipped => new FileDivergenceDecisionJournal(folder.FullName, skipped));
        project = ProjectOver(new DivergenceCountsToldWhole(records, DivergenceDecisionsBound.Default));
        sources.ImportApi(new ImportedApi(Orders, [new RepositoryName(Forge.GitHub, "orders-team/acme-orders")], []));
    }

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public async Task Counts_and_decisions_all_read_are_told_whole()
    {
        await CountAsync();

        Assert.Equal((1, true), await PassAsync());
    }

    [Fact]
    public async Task A_decision_nobody_can_read_is_told_until_it_is_repaired()
    {
        await CountAsync();
        var decisions = Path.Combine(folder.FullName, Team.Value, "divergence-decisions.jsonl");
        await File.WriteAllTextAsync(decisions, "{ torn\n", Stop);

        Assert.Equal((1, false), await PassAsync());
        Assert.Equal((1, false), await PassAsync());

        File.Delete(decisions);
        Assert.Equal((1, true), await PassAsync());
    }

    [Fact]
    public async Task The_counts_of_a_replica_nobody_can_read_are_told_beside_those_of_another()
    {
        await CountAsync();
        await File.WriteAllTextAsync(Path.Combine(folder.FullName, Team.Value, "traffic-counts", "replica-1.json"), "{ torn", Stop);

        Assert.Equal((1, false), await PassAsync());
        Assert.Equal((1, false), await PassAsync());
    }

    // The damaged document does not say which API it was about: every API tells that its traffic was not read whole.
    [Fact]
    public async Task An_API_that_only_the_damaged_counts_knew_is_told_as_read_in_part()
    {
        await CountAsync();
        var counts = Path.Combine(folder.FullName, Team.Value, "traffic-counts", "replica-0.json");
        await File.WriteAllTextAsync(counts, "{ torn", Stop);

        Assert.Equal((null, false), await PassAsync());

        File.Delete(counts);
        Assert.Equal((null, true), await PassAsync());
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    /// <summary>The divergences the pass keeps of acme-orders, none without traffic, and whether they were read whole.</summary>
    private async Task<(int? Found, bool Whole)> PassAsync()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), Stop);
        var reading = (await sources.ReadAsync(Stop))!.Entries.Single().Divergences.Reading;
        return (reading.Check?.Counts.Breaking + reading.Check?.Counts.NonBreaking, reading.Whole);
    }

    private async Task CountAsync()
    {
        var note = new DivergenceKey(new DivergencePlace("request", new DivergenceField(DivergenceLocation.Body, new FieldPath(["note"]))), DivergenceRule.FieldNotDeclared);
        var hour = Now.AddHours(-2);
        await new FileReplicaTrafficCounts(folder.FullName).SaveAsync(ReplicaTrafficCounts.Recall(Team, new ReplicaId("replica-0"), new CountedReceptions(
            new CountedPeriod(new CountingSince(hour), Now),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(Orders, CountedHour.Of(hour)), ApiTrafficCounts.Of(
            [
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(new OperationKey("POST /orders")), new CallCount(12)),
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(new OperationKey("POST /orders"), note), new CallCount(3)),
            ]))]))), Stop);
    }

    private ProjectCatalogueUseCase ProjectOver(DivergenceCountsToldWhole counts)
    {
        var shapes = new YamlContractShapes();
        return new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(), new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                new TestDesignTrafficDivergences(counts, new StalenessThreshold(TimeSpan.FromDays(7)))),
            sources,
            new PassClock(),
            NoProposedApis.Instance);
    }
}
