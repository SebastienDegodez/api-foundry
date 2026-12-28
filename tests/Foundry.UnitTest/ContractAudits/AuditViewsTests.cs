using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ContractAudits;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// What a member reads of the audits (E1.9, E1.18): the ruleset of the latest audit, the category of each rule, the codes of a
/// contract left out; and what the contracts of a team come to when a source does not answer or holds no file.
/// </summary>
public sealed class AuditViewsTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName PaymentRepository = new(Forge.GitHub, "payments/payment-api");

    private readonly InMemorySources sources = new();

    [Fact]
    public void TheOverviewNamesTheRulesetOfTheLatestAuditAndNoneWhenThereIsNoAudit()
    {
        var older = Audited(new RuleIdentity("older", 1), DateTimeOffset.UnixEpoch);
        var newer = Audited(new RuleIdentity("newer", 2), DateTimeOffset.UnixEpoch.AddDays(1));

        Assert.Equal("newer v2", AuditOverviewViewModel.Of([older, newer], [], [], PrimarySource.Git).Ruleset);
        Assert.Equal("newer v2", AuditOverviewViewModel.Of([newer, older], [], [], PrimarySource.Git).Ruleset);
        Assert.Equal(string.Empty, AuditOverviewViewModel.Of([], [], [], PrimarySource.Git).Ruleset);
    }

    [Fact]
    public async Task ARuleHasNoCategoryUnlessItIsASecurityRuleOfAnOwaspCategory()
    {
        var rules = new ListAuditRulesUseCase(new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)), Contributor.OfTheTeam);
        Assert.Equal([string.Empty], (await rules.ListAsync(Payments, TestContext.Current.CancellationToken)).Rules.Select(row => row.Category).Distinct());

        sources.EnableSet(Payments, "security", 1);

        Assert.Equal(
            Enumerable.Range(1, 10).Select(number => "API" + number + ":2023"),
            (await rules.ListAsync(Payments, TestContext.Current.CancellationToken)).Rules.Select(row => row.Category).Where(category => category.Length > 0));
    }

    [Theory]
    [InlineData(ContractNotReadableReason.NotOpenApi, "NOT_OPENAPI")]
    [InlineData(ContractNotReadableReason.TooLarge, "TOO_LARGE")]
    [InlineData(ContractNotReadableReason.Aliases, "ALIASES")]
    [InlineData(ContractNotReadableReason.DuplicateKey, "DUPLICATE_KEY")]
    [InlineData(ContractNotReadableReason.LongKeys, "LONG_KEYS")]
    public void AContractLeftOutIsLoggedWithTheCodeOfItsReason(ContractNotReadableReason reason, string code) => Assert.Equal(code, reason.Code());

    [Fact]
    public async Task AForgeThatDoesNotAnswerIsNamedAndARepositoryWithoutFilesListsNone()
    {
        sources.SetUp(Payments, new TeamSetup(new ContractSource(PaymentRepository, new ContractFilePattern("**/*.yaml")), new DeliveryPlan(DeliveryChannel.Zip, null)));
        sources.Bind(Payments, new RepositoryScope(Forge.GitHub, "payments/*"));

        var unavailable = await Listing(new NoMicrocks(), new Files(unavailable: true)).TeamContractsOfAsync(Payments, TestContext.Current.CancellationToken);
        var empty = await Listing(new NoMicrocks(), new Files(unavailable: false)).TeamContractsOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["git"], unavailable.Unreached);
        Assert.Null(unavailable.Repository);
        Assert.Empty(empty.Unreached);
        Assert.Equal(PaymentRepository, empty.Repository);
        Assert.Empty(empty.Contracts);
    }

    [Fact]
    public async Task AnApiWhoseContractIsNotAnOpenApiOneIsLeftOutOfTheListAndTheOthersAreListed()
    {
        var supported = ApiIdentity.Of("Order API", "1.3");
        var unsupported = ApiIdentity.Of("Soap API", "1.0");
        sources.Bind(Payments, new RepositoryScope(Forge.GitHub, "payments/*"));

        var listed = await Listing(new TwoApis(supported, unsupported), new Files(unavailable: false)).TeamContractsOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["Order API-1.3.yaml"], listed.Contracts.Select(contract => contract.Artifact));
        Assert.Empty(listed.Unreached);
    }

    private static ContractAudited Audited(RuleIdentity ruleset, DateTimeOffset at)
    {
        var audit = new AuditContractUseCase(new Outlined(ContractFixtures.Empty("Order API", "1.3")), new Ruleset(ruleset, Array.Empty<IAuditRule>()))
            .Audit(new ContractOrigin(SourceKind.Microcks, "order-api.yaml"), "contract");
        return new ContractAudited(audit, at);
    }

    private TeamContractsOfDesign Listing(IMicrocksContractsGateway microcks, IRepositoryContractFilesGateway files) =>
        new(new TeamContractSourcesReader(
            new OwnedApis(microcks, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            microcks, new TeamDeclaredContractFiles(new TeamSpaceContracts(sources)), sources, files, sources));

    private sealed class Outlined(ContractOutline outline) : IContractOutlines
    {
        public ContractOutline Outline(string content) => outline;
    }

    private sealed class NoMicrocks : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public static IReadOnlyList<ImportedApi> ImportedApis() => [];

        public static ContractDocument? ContractOf(ApiIdentity api) => null;
    }

    private sealed class TwoApis(ApiIdentity supported, ApiIdentity unsupported) : IMicrocksContractsGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public IReadOnlyList<ImportedApi> ImportedApis() => [new ImportedApi(unsupported, [PaymentRepository], []), new ImportedApi(supported, [PaymentRepository], [])];

        public ContractDocument? ContractOf(ApiIdentity api) =>
            api == supported ? new ContractDocument("Order API-1.3.yaml", "order") : throw new ContractNotSupportedException(api.Name.Value);
    }

    private sealed class Files(bool unavailable) : IRepositoryContractFilesGateway
    {
        public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
            ValueTask.FromResult<RepositoryFiles?>(FilesOn(branch));

        public RepositoryFiles? FilesOn(RepositoryBranch branch) =>
            unavailable ? throw new RepositoryUnavailableException(branch.Repository.Forge) : null;
    }
}
