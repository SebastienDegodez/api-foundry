using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// What a team space sees of the saved audits (API ownership rule, §11 Isolation): the Microcks APIs it owns and the common
/// ones, never another team's; which copy of an API is the primary one; which sources an audit asked for. Not in the Java unit
/// tests: Java proves them by the scenarios of contract-audit and api-ownership.
/// </summary>
public sealed class OwnedAuditsTests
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
    public void ATeamSeesTheMicrocksAuditsOfItsApisAndOfTheCommonOnesAndNoOtherTeamsApi()
    {
        var owned = OwnedWithKeptAudits();

        var overview = owned.Overview(Payments, [], []);

        Assert.Equal(["microcks:Payment API-2.1.yaml", "microcks:Shared API-1.0.yaml"], overview.Contracts.Select(summary => summary.Key));
        Assert.Equal([false, true], overview.Contracts.Select(summary => summary.Common));
        Assert.Equal("microcks:Shared API-1.0.yaml", owned.One(Payments, "microcks:Shared API-1.0.yaml").Key());
        Assert.Equal("microcks:Payment API-2.1.yaml", owned.One(Payments, "microcks:Payment API-2.1.yaml").Key());
        Assert.Throws<ContractAuditNotFoundException>(() => owned.One(Payments, "microcks:Order API-1.3.yaml"));
    }

    [Fact]
    public void AnAuditOfAnApiMicrocksNoLongerHoldsIsNotFoundAndNotShown()
    {
        var owned = OwnedWithKeptAudits();

        Assert.Throws<ContractAuditNotFoundException>(() => owned.One(Payments, "microcks:Gone API-1.0.yaml"));
        Assert.DoesNotContain("microcks:Gone API-1.0.yaml", owned.Overview(Payments, [], []).Contracts.Select(summary => summary.Key));
    }

    [Fact]
    public void WhenMicrocksDoesNotAnswerTheOverviewShowsTheAuditsKeptAndNoneIsCommon()
    {
        var owned = OwnedWithKeptAudits();
        sources.StopMicrocks();

        var overview = owned.Overview(Payments, [], []);

        Assert.Equal(4, overview.Contracts.Count);
        Assert.DoesNotContain(true, overview.Contracts.Select(summary => summary.Common));
    }

    [Fact]
    public void OnlyTheCopyOfThePrimarySourceIsRetrievedAndTheOtherNamesIt()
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
        gitFirst.Audit.Audit(Payments);

        Assert.Equal([(SourceKind.Microcks, null), (SourceKind.Git, PaymentRepository)], calls);
        Assert.Equal("git:payment-api.yaml", gitFirst.Owned.Primary(Payments, "git:payment-api.yaml").Key());
        var secondary = Assert.Throws<ContractIsSecondarySourceException>(() => gitFirst.Owned.Primary(Payments, "microcks:Payment API-2.1.yaml"));
        Assert.Equal(["microcks:Payment API-2.1.yaml", "git:payment-api.yaml"], [secondary.Contract, secondary.Primary]);

        var microcksFirst = Wired(PrimarySource.Microcks, []);
        Assert.Equal("microcks:Payment API-2.1.yaml", microcksFirst.Owned.Primary(Payments, "microcks:Payment API-2.1.yaml").Key());
        Assert.Equal("microcks:Payment API-2.1.yaml", Assert.Throws<ContractIsSecondarySourceException>(() => microcksFirst.Owned.Primary(Payments, "git:payment-api.yaml")).Primary);
    }

    [Fact]
    public void AnImportedApiMicrocksDoesNotHoldIsRefusedAndARepositoryOfNoTeamIsCommon()
    {
        var ownership = new ApiOwnership(sources, new IdentifyRepositoryOwnerUseCase(sources));

        Assert.Equal(GoneApi, Assert.Throws<ImportedApiNotFoundException>(() => ownership.OfImported(GoneApi)).Api);
        Assert.True(new IdentifyRepositoryOwnerUseCase(sources).Identify(null).IsCommon());
    }

    private OwnedAudits OwnedWithKeptAudits()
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

    private (AuditContractsUseCase Audit, OwnedAudits Owned) Wired(PrimarySource primary, List<(SourceKind, RepositoryName?)> calls)
    {
        var ownership = new ApiOwnership(sources, new IdentifyRepositoryOwnerUseCase(sources));
        var declared = new RetrieveDeclaredContractFilesUseCase(sources);
        var owned = new OwnedAudits(sources, ownership, declared, new RetrievePrimarySourceUseCase(new Designated(primary)));
        var audit = new AuditContractsUseCase(
            new ListTeamContractsUseCase(ownership, sources, declared, new RepositoryDeclaration(sources), sources, sources),
            sources,
            new TeamRulesets(new RetrieveAuditRuleChoicesUseCase(sources)),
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
    }
}
