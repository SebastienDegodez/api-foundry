using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// What a team space sees of the saved audits (API ownership rule, §11 Isolation): the Microcks APIs it owns and the common
/// ones, never another team's; which copy of an API is the primary one; which sources an audit asked for. The scenarios of
/// contract-audit and api-ownership prove them too.
/// </summary>
public sealed class OwnedAuditListsTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Orders = new("orders-team");
    private static readonly RepositoryName PaymentRepository = new(Forge.GitHub, "payments/payment-api");
    private static readonly RepositoryName OrderRepository = new(Forge.GitHub, "orders/order-api");
    private static readonly ApiIdentity PaymentApi = ApiIdentity.Of("Payment API", "2.1");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly ApiIdentity SharedApi = ApiIdentity.Of("Shared API", "1.0");
    private static readonly ApiIdentity GoneApi = ApiIdentity.Of("Gone API", "1.0");

    private readonly InMemorySources sources = new();

    [Fact]
    public async Task ATeamSeesTheMicrocksAuditsOfItsApisAndOfTheCommonOnesAndNoOtherTeamsApi()
    {
        var owned = OwnedWithKeptAudits();

        var overview = await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(owned), Payments, [], [], TestContext.Current.CancellationToken);

        Assert.Equal(["microcks:Payment API-2.1.yaml", "microcks:Shared API-1.0.yaml"], overview.Contracts.Select(summary => summary.Key));
        Assert.Equal([false, true], overview.Contracts.Select(summary => summary.Common));
        Assert.Equal("microcks:Shared API-1.0.yaml", (await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(owned), Payments, "microcks:Shared API-1.0.yaml", TestContext.Current.CancellationToken)).Key());
        Assert.Equal("microcks:Payment API-2.1.yaml", (await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(owned), Payments, "microcks:Payment API-2.1.yaml", TestContext.Current.CancellationToken)).Key());
        await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(owned), Payments, "microcks:Order API-1.3.yaml", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnAuditOfAnApiMicrocksNoLongerHoldsIsNotFoundAndNotShown()
    {
        var owned = OwnedWithKeptAudits();

        await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(owned), Payments, "microcks:Gone API-1.0.yaml", TestContext.Current.CancellationToken));
        var keys = (await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(owned), Payments, [], [], TestContext.Current.CancellationToken)).Contracts.Select(summary => summary.Key);
        Assert.DoesNotContain("microcks:Gone API-1.0.yaml", keys);
    }

    [Fact]
    public async Task WhenMicrocksDoesNotAnswerTheOverviewShowsTheAuditsKeptAndNoneIsCommon()
    {
        var owned = OwnedWithKeptAudits();
        sources.StopMicrocks();

        var overview = await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(owned), Payments, [], [], TestContext.Current.CancellationToken);

        Assert.Equal(4, overview.Contracts.Count);
        Assert.DoesNotContain(true, overview.Contracts.Select(summary => summary.Common));
    }

    [Fact]
    public async Task OnlyTheCopyOfThePrimarySourceIsRetrievedAndTheOtherNamesIt()
    {
        sources.SetUp(Payments, new TeamSetup(new ContractSource(PaymentRepository, new ContractFilePattern("**/*.yaml")), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(Payments, new RepositoryScope(Forge.GitHub, "payments/*"));
        var outline = ContractFixtures.Empty("Payment API", "2.1");
        sources.ImportApi(PaymentApi, "Payment API-2.1.yaml", "payment-microcks", outline);
        sources.ImportFrom(PaymentApi, PaymentRepository);
        sources.Commit(ContractLocation.Of(Forge.GitHub, PaymentRepository.Value, "main", "payment-api.yaml"), "payment-git", outline);
        sources.Replace(Payments, SourceKind.File, null, [Audited(SourceKind.File, "payment-api.yaml", PaymentApi)]);
        var calls = new List<(SourceKind Source, RepositoryName? ReadFrom)>();

        var gitFirst = Wired(PrimarySource.Git, calls);
        await gitFirst.Audit.AuditAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal([(SourceKind.Microcks, null), (SourceKind.Git, PaymentRepository)], calls);
        Assert.Equal("git:payment-api.yaml", (await OwnedAuditLists.PrimaryAsync(OwnedAuditReads.Of(gitFirst.Owned), Payments, "git:payment-api.yaml", TestContext.Current.CancellationToken)).Key());
        var secondary = await Assert.ThrowsAsync<ContractIsSecondarySourceException>(async () =>
            await OwnedAuditLists.PrimaryAsync(OwnedAuditReads.Of(gitFirst.Owned), Payments, "microcks:Payment API-2.1.yaml", TestContext.Current.CancellationToken));
        Assert.Equal(["microcks:Payment API-2.1.yaml", "git:payment-api.yaml"], [secondary.Contract, secondary.Primary]);

        var microcksFirst = Wired(PrimarySource.Microcks, []);
        var microcksPrimary = await OwnedAuditLists.PrimaryAsync(OwnedAuditReads.Of(microcksFirst.Owned), Payments, "microcks:Payment API-2.1.yaml", TestContext.Current.CancellationToken);
        Assert.Equal("microcks:Payment API-2.1.yaml", microcksPrimary.Key());
        var refusedSecondary = await Assert.ThrowsAsync<ContractIsSecondarySourceException>(async () =>
            await OwnedAuditLists.PrimaryAsync(OwnedAuditReads.Of(microcksFirst.Owned), Payments, "git:payment-api.yaml", TestContext.Current.CancellationToken));
        Assert.Equal("microcks:Payment API-2.1.yaml", refusedSecondary.Primary);
    }

    private IOwnedAuditSources OwnedWithKeptAudits()
    {
        sources.Bind(Payments, new RepositoryScope(Forge.GitHub, "payments/*"));
        sources.Bind(Orders, new RepositoryScope(Forge.GitHub, "orders/*"));
        foreach (var (api, importer) in new (ApiIdentity, RepositoryName?)[] { (PaymentApi, PaymentRepository), (OrderApi, OrderRepository), (SharedApi, null) })
        {
            sources.ImportApi(api, api.Name.Value + "-" + api.Version.Value + ".yaml", api.Name.Value, ContractFixtures.Empty(api.Name.Value, api.Version.Value));
            if (importer is not null)
            {
                sources.ImportFrom(api, importer);
            }
        }
        sources.Replace(
            Payments,
            SourceKind.Microcks,
            null,
            [.. new[] { PaymentApi, OrderApi, SharedApi, GoneApi }.Select(api => Audited(SourceKind.Microcks, api.Name.Value + "-" + api.Version.Value + ".yaml", api))]);
        return Wired(PrimarySource.Git, []).Owned;
    }

    private (AuditContractsUseCase Audit, IOwnedAuditSources Owned) Wired(PrimarySource primary, List<(SourceKind, RepositoryName?)> calls)
    {
        var ownership = new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader());
        var declared = new TeamSpaceContracts(sources);
        var owned = new OwnedAuditSourceReader(
            sources,
            ownership,
            new TeamDeclaredRepositories(declared),
            new TeamPrimarySources(new TeamSpacePrimarySources(new Designated(primary))));
        var audit = new AuditContractsUseCase(
            new DesignTeamContracts(new TeamContractsOfDesign(new TeamContractSourcesReader(ownership, sources,
                    new TeamDeclaredContractFiles(declared), sources, sources, sources))),
            sources,
            new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)),
            new StoppedClock(),
            new Recording(sources, calls),
            owned,
            sources);
        return (audit, owned);
    }

    private static ContractAudited Audited(SourceKind source, string artifact, ApiIdentity api)
    {
        var audit = new AuditContractUseCase(new Outlined(ContractFixtures.Empty(api.Name.Value, api.Version.Value)), Ruleset.Foundry())
            .Audit(new ContractOrigin(source, artifact), "contract");
        return new ContractAudited(audit, DateTimeOffset.UnixEpoch);
    }

    private sealed class Outlined(ContractOutline outline) : IContractOutlines
    {
        public ContractOutline Outline(string content) => outline;
    }

    private sealed class Designated(PrimarySource primary) : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => primary;
    }

    private sealed class Recording(IContractAuditsGateway audits, List<(SourceKind, RepositoryName?)> calls) : IContractAuditsGateway
    {
        public void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited)
        {
            calls.Add((source, readFrom));
            audits.Replace(teamSpaceId, source, readFrom, audited);
        }

        public AuditsKept Kept(TeamSpaceId teamSpaceId) => audits.Kept(teamSpaceId);

        public ValueTask ReplaceAsync(
            TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken)
        {
            calls.Add((source, readFrom));
            return audits.ReplaceAsync(teamSpaceId, source, readFrom, audited, cancellationToken);
        }

        public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            audits.KeptAsync(teamSpaceId, cancellationToken);
    }
}
