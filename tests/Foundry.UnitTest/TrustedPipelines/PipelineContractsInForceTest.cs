using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.TrustedPipelines;

/// <summary>
/// What the catalogue tells the trusted pipelines (EP-007): the contract in force, never the one Microcks holds for the replays of a pull request nobody
/// merged, and the private APIs a person is not told of, those the catalogue holds no more included (A5.2).
/// </summary>
public sealed class PipelineContractsInForceTest
{
    private static readonly DateTimeOffset PassedAt = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly TeamSpaceId Team = new("payments-team");

    [Theory]
    [InlineData(true, "2.4.0")]
    [InlineData(false, "2.3.0")]
    public async Task A_version_a_pull_request_proposes_is_served_once_merged_and_the_one_before_until_then(bool merged, string served)
    {
        var contract = await Contracts(Catalogue("2.4.0", VersionsInForce.None, Proposal(merged))).InForceAsync(Payments, Team, Stop);

        Assert.Equal(served, contract.Version.Value);
        Assert.Contains("version: " + served, contract.Content, StringComparison.Ordinal);
    }

    // Its comparison is gone, the pass remembers that nobody merged it.
    [Fact]
    public async Task A_version_set_apart_as_only_proposed_is_no_contract_in_force_for_a_pipeline_nor_for_an_SDK()
    {
        var proposed = ApiIdentity.Of("acme-payments", "2.4.0");
        var alone = Catalogue("2.4.0", VersionsInForce.Of([], [proposed]));
        var after = Catalogue("2.4.0", VersionsInForce.Of([ApiIdentity.Of("acme-payments", "2.3.0")], [proposed]));
        var again = Catalogue("2.4.0", VersionsInForce.Of([proposed], [proposed]));

        Assert.Equal(Payments, (await Assert.ThrowsAsync<PipelineContractNotInForceException>(() => Contracts(alone).InForceAsync(Payments, Team, Stop))).Api);
        Assert.Equal("2.3.0", (await Contracts(after).InForceAsync(Payments, Team, Stop)).Version.Value);
        Assert.Equal((null, null, "2.4.0"), (alone.VersionInForceOf(Payments)?.Value, after.VersionInForceOf(Payments)?.Value, again.VersionInForceOf(Payments)?.Value));
    }

    [Fact]
    public async Task A_version_in_force_Microcks_holds_no_more_cannot_be_read_now()
    {
        var contracts = Contracts(Catalogue("2.4.0", VersionsInForce.None, Proposal(merged: false)), "2.4.0");

        Assert.Equal(Payments, (await Assert.ThrowsAsync<PipelineContractUnreadableException>(() => contracts.InForceAsync(Payments, Team, Stop))).Api);
    }

    // A person who names no version asks for the one in force: « cannot be read now », never « no longer served ».
    [Fact]
    public async Task A_person_who_asks_for_the_contract_in_force_reads_that_it_cannot_be_read_now()
    {
        var read = new ReadClientContractUseCase(new Kept(Catalogue("2.4.0", VersionsInForce.None)), new Texts(["2.3.0"]), new YamlMockServedContracts(), new Uri("http://microcks:8080"), SignedInUser.MemberOf("payments-team"));

        await Assert.ThrowsAsync<CatalogueContractUnavailableException>(() => read.HandleAsync(new ReadClientContractQuery(Payments), Stop));
    }

    [Fact]
    public async Task The_private_APIs_a_person_is_not_told_of_are_those_of_other_teams_and_those_the_catalogue_holds_no_more()
    {
        var catalogue = Catalogue("2.4.0", VersionsInForce.None);

        Assert.Equal(["acme-gone"], await HiddenAsync(catalogue, Team));
        Assert.Equal(["acme-gone", "acme-payments"], await HiddenAsync(catalogue, new TeamSpaceId("checkout-team")));
    }

    // Before the first pass nobody knows whose API is whose: no pipeline is authorised, and the private ones stay untold.
    [Fact]
    public async Task Before_the_first_pass_no_team_owns_an_API_and_every_private_one_is_hidden()
    {
        Assert.Empty(await new TeamSpaceApis(new Kept(null)).OwnedByAsync(Team, [Team], Stop));
        Assert.Equal(["acme-gone", "acme-payments"], await HiddenAsync(null, Team));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static async Task<IEnumerable<string>> HiddenAsync(InternalCatalogue? catalogue, TeamSpaceId team) =>
        (await new TeamSpaceApis(new Kept(catalogue)).HiddenFromAsync([team], Stop)).Select(api => api.Value).Order(StringComparer.Ordinal);

    private static CataloguePipelineContracts Contracts(InternalCatalogue catalogue, params string[] held) =>
        new(new OwnedContracts(new Kept(catalogue), new Texts(held.Length == 0 ? ["2.3.0", "2.4.0"] : held), new YamlMockServedContracts(), new Uri("http://microcks:8080")));

    private static InternalCatalogue Catalogue(string held, VersionsInForce memory, params VersionComparison[] proposals)
    {
        var pass = new CataloguePass(PassedAt, VersionComparisons.Of(proposals));
        return InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(new ApiIdentity(Payments, new ApiVersion(held)), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([Team]), new ImportDate(PassedAt)))], []),
            pass with { Timeline = pass.Timeline with { InForce = memory } });
    }

    private static VersionComparison Proposal(bool merged)
    {
        var comparison = new VersionComparison(
            new ComparisonSubject(Payments, new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, "payments-team/acme-payments-api"), new PullRequestNumber(42)),
                new PullRequestHead(new Uri("https://github.com/payments-team/acme-payments-api/pull/42"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion("2.4.0")), new ComparisonPrint(new OperationsPrint("print-2.3.0"), new OperationsPrint("print-2.4.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(PassedAt), ChangedOperations.Of([]))));
        return merged ? comparison.MergedOn(PassedAt) : comparison;
    }

    private sealed class Kept(InternalCatalogue? catalogue) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(catalogue);

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of(
            new List<string> { "acme-payments", "acme-gone" }.Select(api => KeyValuePair.Create(new ApiName(api), MadePrivate))));

        private static VisibilityDecisions MadePrivate => VisibilityDecisions.Of([new VisibilityDecision(
            new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", Team), PassedAt))]);
    }

    /// <summary>What Microcks holds: these versions of acme-payments.</summary>
    private sealed class Texts(string[] held) : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(held.Contains(api.Version.Value)
            ? new ImportedContractText("openapi.yaml", $"openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: {api.Version.Value}\npaths: {{}}\n")
            : null);

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }
}
