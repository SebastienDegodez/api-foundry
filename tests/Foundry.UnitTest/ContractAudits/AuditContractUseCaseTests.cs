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
using static Foundry.UnitTest.ContractAudits.ContractFixtures;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// The audit of one contract text the command line asks (E1.9, E1.6), the refusal of a contract key the team space has
/// not audited (E1.9, §11 Isolation), and what a saved git audit keeps of its repository.
/// </summary>
public sealed class AuditContractUseCaseTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName PaymentRepository = new(Forge.GitHub, "payments/payment-api");

    private static readonly ContractOutline PaymentApi = new(
        ApiIdentity.Of("Payment API", "2.1"),
        new OutlineBody(
            new OperationOutlines(
            [
                new OperationOutline(
                    Location.Of(Site.Operation(new OperationKey("GET /payments/{paymentId}")), 8),
                    new DeclaredResponses([new DeclaredResponse("200", ResponseBody.WithExample), new DeclaredResponse("404", ResponseBody.None)])),
            ]),
            new ContractTerms(new ContractReferences([], []), new PropertyNames([]))));

    [Fact]
    public void TheCliAuditsOneContractTextUnderItsOrigin()
    {
        var origin = new ContractOrigin(SourceKind.File, "contracts/payment-api.yaml");

        var audit = new AuditContractUseCase(new FixedOutline(PaymentApi), Ruleset.Foundry()).Audit(origin, "payment-api.yaml");

        Assert.Equal(
            ["Payment API 2.1", "file:contracts/payment-api.yaml", "foundry v1", "0"],
            [audit.Contract.Api.DisplayName(), audit.Contract.Key(), audit.Report.Ruleset.Text(), audit.Report.Findings.Values.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
    }

    [Fact]
    public async Task AContractKeyTheTeamSpaceHasNotAuditedIsNotFound()
    {
        var audit = new AuditContractUseCase(new FixedOutline(PaymentApi), Ruleset.Foundry())
            .Audit(new ContractOrigin(SourceKind.Microcks, "Payment API-2.1.yaml"), "payment");
        var microcks = new MicrocksWith(ImportedApi.Of(PaymentApi.Api));
        var retrieve = new RetrieveContractAuditUseCase(new OwnedAuditSourceReader(
            new KeptAudits([new ContractAudited(audit, DateTimeOffset.UnixEpoch)], null),
            new OwnedApis(microcks, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(new Bindings())), new InMemoryContractReader()),
            new TeamDeclaredRepositories(new TeamSpaceContracts(new Setups(null))),
            new TeamPrimarySources(new TeamSpacePrimarySources(new GitSource()))));

        Assert.Equal(audit, (await retrieve.RetrieveAsync(Payments, "microcks:Payment API-2.1.yaml", TestContext.Current.CancellationToken)).Audit);
        await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await retrieve.RetrieveAsync(Payments, "git:payment-api.yaml", TestContext.Current.CancellationToken));
    }

    // API ownership rule: a saved audit of the team's repository stays the team's only while the administrator's binding of
    // that repository admits it
    [Fact]
    public async Task AGitAuditOfARepositoryNowBoundToAnotherTeamIsNoLongerShown()
    {
        var audits = GitAuditReadFrom(PaymentRepository);
        var own = Owned(audits, Binding(Payments, "payments/*"));
        var moved = Owned(audits, Binding(Payments, "payments/*"), Binding(new TeamSpaceId("orders-team"), "payments/payment-api"));

        Assert.Equal(["git:payment-api.yaml"], (await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(own), Payments, [], [], TestContext.Current.CancellationToken)).Contracts.Select(summary => summary.Key));
        Assert.Equal("git:payment-api.yaml", (await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(own), Payments, "git:payment-api.yaml", TestContext.Current.CancellationToken)).Key());
        Assert.Empty((await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(moved), Payments, [], [], TestContext.Current.CancellationToken)).Contracts);
        await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(moved), Payments, "git:payment-api.yaml", TestContext.Current.CancellationToken));
    }

    // §11 Isolation: a saved git audit is checked against the repository it was read from, never against the one the team
    // declares now; a team that declared another repository, not read yet, sees none of the former's audits, whoever owns it
    [Fact]
    public async Task AGitAuditReadFromAnotherRepositoryThanTheDeclaredOneIsNotShown()
    {
        var former = new RepositoryName(Forge.GitHub, "orders/order-api");
        var ownsBoth = Owned(GitAuditReadFrom(former), Binding(Payments, "payments/*"), Binding(Payments, "orders/*"));
        var ownsOnlyTheDeclared = Owned(GitAuditReadFrom(former), Binding(Payments, "payments/*"), Binding(new TeamSpaceId("orders-team"), "orders/*"));
        var neverRead = Owned(GitAuditReadFrom(null), Binding(Payments, "payments/*"));

        foreach (var owned in new[] { ownsBoth, ownsOnlyTheDeclared, neverRead })
        {
            Assert.Empty((await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(owned), Payments, [], [], TestContext.Current.CancellationToken)).Contracts);
            await Assert.ThrowsAsync<ContractAuditNotFoundException>(async () => await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(owned), Payments, "git:payment-api.yaml", TestContext.Current.CancellationToken));
        }
    }

    private static KeptAudits GitAuditReadFrom(RepositoryName? repository)
    {
        var audit = new AuditContractUseCase(new FixedOutline(PaymentApi), Ruleset.Foundry())
            .Audit(new ContractOrigin(SourceKind.Git, "payment-api.yaml"), "payment");
        return new KeptAudits([new ContractAudited(audit, DateTimeOffset.UnixEpoch)], repository);
    }

    private static OwnedAuditSourceReader Owned(IContractAuditsGateway audits, params TeamBinding[] bindings)
    {
        var declared = new TeamSetup(new ContractSource(PaymentRepository, new ContractFilePattern("**/*.yaml")), new DeliveryPlan(DeliveryChannel.Zip, null));
        return new OwnedAuditSourceReader(
            audits,
            new OwnedApis(new MicrocksWith(), new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(new Bindings(bindings))), new InMemoryContractReader()),
            new TeamDeclaredRepositories(new TeamSpaceContracts(new Setups(declared))),
            new TeamPrimarySources(new TeamSpacePrimarySources(new GitSource())));
    }

    private static TeamBinding Binding(TeamSpaceId team, string pattern) => new(team, new RepositoryScope(Forge.GitHub, pattern));

    private sealed class FixedOutline(ContractOutline outline) : IContractOutlines
    {
        public ContractOutline Outline(string content) => outline;
    }

    private sealed class KeptAudits(IReadOnlyList<ContractAudited> kept, RepositoryName? readFrom) : IContractAuditsGateway
    {
        public void Replace(TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited) =>
            throw new NotSupportedException();

        public AuditsKept Kept(TeamSpaceId teamSpaceId) => new(kept, readFrom);

        public ValueTask ReplaceAsync(
            TeamSpaceId teamSpaceId, SourceKind source, RepositoryName? readFrom, IReadOnlyList<ContractAudited> audited, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Kept(teamSpaceId));
    }

    private sealed class MicrocksWith(params ImportedApi[] apis) : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public IReadOnlyList<ImportedApi> ImportedApis() => apis;

        public ContractDocument? ContractOf(ApiIdentity api) => null;
    }

    private sealed class Bindings(params TeamBinding[] bindings) : IInstanceBindings
    {
        public RepositoryOwners Owners() => new(bindings);
    }

    private sealed class Setups(TeamSetup? setup) : ITeamSetupsGateway
    {
        public SetupState State(TeamSpaceId teamSpaceId) => throw new NotSupportedException();

        public TeamSetup? Setup(TeamSpaceId teamSpaceId) => setup;

        public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => throw new NotSupportedException();

        public ValueTask<SetupState> StateAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<TeamSetup?> SetupAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(setup);

        public ValueTask RecordAsync(TeamSpaceId teamSpaceId, TeamSetup setup, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class GitSource : ITeamContractSourcesGateway
    {
        public ValueTask<global::Foundry.Domain.SharedKernel.PrimarySource> PrimarySourceAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(PrimarySource(teamSpaceId));

        public PrimarySource PrimarySource(TeamSpaceId teamSpaceId) => Foundry.Domain.SharedKernel.PrimarySource.Git;
    }
}
