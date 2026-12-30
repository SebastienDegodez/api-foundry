using Foundry.Application.ContractAudits;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// The rules of a pass of the projection for the proposed versions that no scenario reaches (FR-301, NFR-03, Q1, Q3),
/// through the same use cases and doubles as <c>api-changes.feature</c>: a head that did not move reads no file; a pass
/// goes on when Microcks no longer holds an API, holds no contract of it, or a forge does not answer; the first file by
/// path order of an API is its proposed version; a version with the shape and the version in force proposes nothing; a
/// version in force that cannot be read is compared unavailable; an operation is named by its <c>operationId</c>, in the
/// contract in force for a removed one, else by its verb and path; the page of a proposed version is never « première
/// version », nor the page of an API Microcks holds in two versions, and the page of an API the catalogue does not hold
/// is empty; an Events API is never compared with an OpenAPI contract, and a GraphQL API is never compared, its forge never read.
/// </summary>
public sealed class ProposedVersionPassTests
{
    private const string PaymentsApi = "acme-payments";
    private const string GeoApi = "geo-referential";
    private static readonly RepositoryName PaymentsContracts = new(Forge.GitHub, "acme/payments-contracts");
    private static readonly DateTimeOffset FirstPass = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NextPass = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly ProposedVersionSources sources = new();
    private readonly PassTime clock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ReadApiChangesUseCase readChanges;

    public ProposedVersionPassTests()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new CountedCompatibility(new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)), sources),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                sources),
            sources,
            clock,
            NoProposedApis.Instance);
        readChanges = new ReadApiChangesUseCase(sources, new Foundry.UnitTest.Catalogue.NoKeptOperations(), new Foundry.UnitTest.MigrationGuides.KeptReviews(), new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), TimeProvider.System), SignedInUser.MemberOf());
        sources.Bind(new TeamBinding(new TeamSpaceId("payments-team"), new RepositoryScope(Forge.GitHub, PaymentsContracts.Value)));
    }

    [Fact]
    public async Task A_pass_at_a_head_that_did_not_move_reads_no_contract_file_and_keeps_the_comparison_with_its_date()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        await Pass(FirstPass);

        await Pass(NextPass);

        Assert.Equal(1, sources.ContractReads);
        Assert.Equal(0, sources.OutcomeReads);
        Assert.Equal(1, sources.Classifications);
        Assert.Equal(4, sources.ContractTextReads);
        Assert.Equal(FirstPass, Assert.Single((await PageOf(PaymentsApi)).Comparisons).ComparedAt);
    }

    // A reader between two steps of a pass, as the pass of the partner companies, never finds an API without its examples (FR-104).
    [Fact]
    public async Task A_pass_keeps_the_examples_of_an_API_until_it_reads_them_again_unless_its_version_changed()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        await Pass(FirstPass);
        var example = new DeliveredApiExample(new ExampleOfOperation(new OperationKey("POST /refunds"), "remboursement-partiel-25-eur"),
            new ExampleTrace(new ExampleMaking(new ExampleAnswer("boundary-values", "201"), new ValueList<string>([])),
                new ExampleProof(new ExampleEndorsement(null, FirstPass), new ExampleReplay(ReplayOutcome.Passed, FirstPass))));
        await sources.WriteAsync((await KeptAsync()).WithEach(entry => entry.ExaminedAs(ApiExamples.Of([example]))), TestContext.Current.CancellationToken);

        await Pass(NextPass);
        Assert.Equal([example], Assert.Single((await KeptAsync()).Entries).Examples.All);

        Import(PaymentsApi, "3.0.0", Reference(PaymentsApi, "3.0.0"));
        await Pass(NextPass);
        Assert.Empty(Assert.Single((await KeptAsync()).Entries).Examples.All);
    }

    // FR-405: the version a client is locked to stays served once another one is in force, whatever a forgotten pull request proposes.
    [Fact]
    public async Task A_version_a_pass_saw_in_force_stays_known_as_such_while_an_open_pull_request_proposes_its_number_again()
    {
        var locked = ApiIdentity.Of(PaymentsApi, "2.4.1");
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        await Pass(FirstPass);
        Import(PaymentsApi, "3.0.0", Reference(PaymentsApi, "3.0.0"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "2.4.1"));

        await Pass(NextPass);
        await Pass(NextPass);

        var kept = await KeptAsync();
        Assert.True(kept.Comparisons.OnlyPropose(locked));
        Assert.True(kept.HasBeenInForce(locked));
        Assert.Equal([locked, ApiIdentity.Of(PaymentsApi, "3.0.0")], kept.InForce);
    }

    // FR-405, FR-302: Microcks holds the version of an open pull request for its replays; it is never remembered as in force.
    [Fact]
    public async Task A_version_Microcks_holds_only_for_the_replays_of_an_open_pull_request_is_never_remembered_as_in_force()
    {
        var proposed = ApiIdentity.Of(PaymentsApi, "3.0.0");
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        await Pass(FirstPass);
        Import(PaymentsApi, "3.0.0", Reference(PaymentsApi, "3.0.0"));
        await Pass(NextPass);
        await Pass(NextPass);
        Assert.Empty((await KeptAsync()).Comparisons);
        Import(PaymentsApi, "4.0.0", Reference(PaymentsApi, "2.4.1"));

        await Pass(NextPass);

        var kept = await KeptAsync();
        Assert.False(kept.HasBeenInForce(proposed));
        Assert.Equal([ApiIdentity.Of(PaymentsApi, "2.4.1"), ApiIdentity.Of(PaymentsApi, "4.0.0")], kept.InForce);
    }

    [Fact]
    public async Task A_version_whose_pull_request_is_merged_is_remembered_as_in_force()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        await Pass(FirstPass);
        sources.End(42, new PullRequestOutcome(PullRequestState.Merged, NextPass));
        Import(PaymentsApi, "3.0.0", Reference(PaymentsApi, "3.0.0"));

        await Pass(NextPass);

        Assert.Equal([ApiIdentity.Of(PaymentsApi, "2.4.1"), ApiIdentity.Of(PaymentsApi, "3.0.0")], (await KeptAsync()).InForce);
        Assert.Empty((await KeptAsync()).InForce.OnlyProposed);
    }

    private async Task<InternalCatalogue> KeptAsync() => (await sources.ReadAsync(TestContext.Current.CancellationToken))!;

    [Fact]
    public async Task A_pull_request_no_longer_open_is_asked_to_its_forge_once_for_each_of_its_comparisons()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        Import(GeoApi, "1.3.0", Reference(GeoApi, "1.3.0"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        sources.AlsoChange(42, "geo-referential.yaml", Reference(GeoApi, "1.4.0"));
        await Pass(FirstPass);
        Assert.Equal(0, sources.OutcomeReads);
        sources.End(42, new PullRequestOutcome(PullRequestState.Merged, NextPass));

        await Pass(NextPass);

        Assert.Equal(2, sources.OutcomeReads);
        Assert.Equal(NextPass, Assert.Single((await PageOf(PaymentsApi)).Comparisons).MergedAt);
        Assert.Equal(NextPass, Assert.Single((await PageOf(GeoApi)).Comparisons).MergedAt);
    }

    [Fact]
    public async Task An_API_Microcks_no_longer_holds_loses_its_comparison_and_the_pass_goes_on()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        Import(GeoApi, "1.3.0", Reference(GeoApi, "1.3.0"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        sources.AlsoChange(42, "geo-referential.yaml", Reference(GeoApi, "1.4.0"));
        await Pass(FirstPass);
        sources.Delete(ApiIdentity.Of(PaymentsApi, "2.4.1"));

        await Pass(NextPass);

        Assert.Empty((await PageOf(PaymentsApi)).Comparisons);
        Assert.Equal(["1.3.0 → 1.4.0"], (await Compared(GeoApi)));
    }

    [Fact]
    public async Task A_repository_whose_forge_does_not_answer_keeps_its_comparisons_as_they_are()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        await Pass(FirstPass);
        sources.Unreachable(PaymentsContracts);

        await Pass(NextPass);

        Assert.Equal(FirstPass, Assert.Single((await PageOf(PaymentsApi)).Comparisons).ComparedAt);
    }

    // One pull request never stops the projection of the other APIs: a contract too heavy for the memory included.
    [Fact]
    public async Task Whatever_fails_for_one_API_the_versions_of_the_others_are_compared_and_the_failure_is_told_once_the_catalogue_is_written()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        Import(GeoApi, "2.4.1", OfGeo("2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        await Pass(FirstPass);
        var before = Assert.Single((await KeptAsync()).Comparisons);
        // Imported again otherwise, its version in force is compared again.
        Import(PaymentsApi, "2.4.1", Refunds("2.4.1", RefundsGet));
        sources.AlsoChange(42, "geo-referential.yaml", OfGeo("3.0.0"));
        var heavy = new InsufficientMemoryException();
        sources.Failing = proposed => proposed.Contains(PaymentsApi, StringComparison.Ordinal) ? heavy : null;

        var told = await Assert.ThrowsAsync<VersionsNotComparedException>(() => Pass(NextPass));

        var failure = Assert.IsType<VersionNotComparedException>(Assert.Single(told.InnerExceptions));
        Assert.Same(heavy, failure.InnerException);
        Assert.Equal("A version proposed by the pull request 42 of acme/payments-contracts could not be compared", failure.Message);
        Assert.StartsWith("Some proposed versions could not be compared", told.Message, StringComparison.Ordinal);
        var kept = await KeptAsync();
        Assert.Equal(NextPass, kept.ProjectedAt);
        Assert.Equal([before], kept.Comparisons.Of(new ApiName(PaymentsApi)));
        Assert.Equal(NextPass, Assert.Single(kept.Comparisons.Of(new ApiName(GeoApi))).ComparedAt());
    }

    [Fact]
    public async Task A_pull_request_that_cannot_be_read_for_another_reason_than_its_forge_keeps_its_comparisons_and_the_others_are_compared()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        Import(GeoApi, "2.4.1", OfGeo("2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        await Pass(FirstPass);
        var before = Assert.Single((await KeptAsync()).Comparisons);
        Import(PaymentsApi, "2.4.1", Refunds("2.4.1", RefundsGet));
        sources.Open(PaymentsContracts, 43, "c7d8e9f", "geo-referential.yaml", OfGeo("3.0.0"));
        var malformed = new FormatException();
        sources.FailingRead = number => number == 42 ? malformed : null;

        var told = await Assert.ThrowsAsync<VersionsNotComparedException>(() => Pass(NextPass));

        Assert.Same(malformed, Assert.Single(told.InnerExceptions).InnerException);
        Assert.Equal([before], (await KeptAsync()).Comparisons.Of(new ApiName(PaymentsApi)));
        Assert.Single((await KeptAsync()).Comparisons.Of(new ApiName(GeoApi)));
    }

    [Fact]
    public async Task What_reads_the_catalogue_runs_though_a_version_could_not_be_compared_and_not_when_the_projection_failed()
    {
        var ran = 0;
        Task Following(PassId pass, CancellationToken stopping) => Task.FromResult(++ran);
        var uncompared = new VersionsNotComparedException([]);

        var told = await Assert.ThrowsAsync<AggregateException>(() =>
            CatalogueModule.ThenWhateverIsUncompared((_, _) => throw uncompared, Following)(PassId.New(), TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CatalogueModule.ThenWhateverIsUncompared((_, _) => throw new InvalidOperationException(), Following)(PassId.New(), TestContext.Current.CancellationToken));

        Assert.Same(uncompared, Assert.Single(told.InnerExceptions));
        Assert.Equal(1, ran);
        await CatalogueModule.ThenWhateverIsUncompared((_, _) => Task.CompletedTask, Following)(PassId.New(), TestContext.Current.CancellationToken);
        Assert.Equal(2, ran);
    }

    [Fact]
    public async Task A_stop_of_the_host_during_a_comparison_ends_the_pass_and_writes_nothing()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        sources.Failing = _ => new OperationCanceledException();

        await Assert.ThrowsAsync<OperationCanceledException>(() => Pass(FirstPass));

        Assert.Null(await sources.ReadAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_API_whose_version_in_force_Microcks_holds_no_contract_of_has_no_comparison_and_the_pass_goes_on()
    {
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of(PaymentsApi, "2.4.1"), [PaymentsContracts], []) { ImportedAt = FirstPass });
        Import(GeoApi, "1.3.0", Reference(GeoApi, "1.3.0"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        sources.AlsoChange(42, "geo-referential.yaml", Reference(GeoApi, "1.4.0"));

        await Pass(FirstPass);

        Assert.Empty((await PageOf(PaymentsApi)).Comparisons);
        Assert.Equal(["1.3.0 → 1.4.0"], (await Compared(GeoApi)));
    }

    [Fact]
    public async Task Of_two_files_of_the_same_API_a_pull_request_changes_the_first_by_path_is_its_proposed_version()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "z/acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));
        sources.AlsoChange(42, "a/acme-payments.yaml", Reference(PaymentsApi, "3.1.0"));

        await Pass(FirstPass);

        Assert.Equal(["2.4.1 → 3.1.0"], (await Compared(PaymentsApi)));
    }

    [Fact]
    public async Task A_version_with_the_shape_and_the_version_in_force_proposes_nothing()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "2.4.1").Replace("The version of acme-payments in force", "Reworded"));

        await Pass(FirstPass);

        Assert.Equal(0, sources.Classifications);
        Assert.Equal(2, sources.ContractTextReads);
        Assert.Empty((await PageOf(PaymentsApi)).Comparisons);
    }

    [Fact]
    public async Task A_version_in_force_whose_shape_cannot_be_read_is_compared_unavailable_without_any_change()
    {
        Import(PaymentsApi, "2.4.1", "swagger: '2.0'\ninfo:\n  title: acme-payments\n  version: '2.4.1'\npaths: {}\n");
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));

        await Pass(FirstPass);

        var comparison = Assert.Single((await PageOf(PaymentsApi)).Comparisons);
        Assert.True(comparison.Unavailable);
        Assert.Empty(comparison.Operations);
    }

    [Fact]
    public async Task A_removed_operation_is_named_by_its_operationId_in_force_and_one_without_operationId_by_its_verb_and_path()
    {
        Import(PaymentsApi, "2.4.1", Refunds("2.4.1", RefundsGet + CancelWith("[id, reason]")));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Refunds("3.0.0", CancelWith("[id]")));

        await Pass(FirstPass);

        Assert.Equal(
            ["DELETE /refunds/{refundId}/cancel", "refunds.get"],
            Assert.Single((await PageOf(PaymentsApi)).Comparisons).Operations.Select(operation => operation.Operation).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task The_page_of_the_only_version_of_an_API_with_a_proposed_version_shows_it_proposed_and_not_as_a_first_version()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));

        await Pass(FirstPass);

        var page = (await PageOf(PaymentsApi));
        Assert.False(page.FirstVersion);
        Assert.Equal(VersionComparisonViewModel.Proposed, Assert.Single(page.Comparisons).State);
    }

    [Fact]
    public async Task The_page_of_an_API_Microcks_holds_in_two_versions_without_a_comparison_is_not_a_first_version()
    {
        Import(PaymentsApi, "2.3.0", Refunds("2.3.0", RefundsGet));
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));

        await Pass(FirstPass);

        var page = (await PageOf(PaymentsApi));
        Assert.False(page.FirstVersion);
        Assert.Empty(page.Comparisons);
    }

    [Theory]
    [InlineData(ImportedApiProtocol.Events)]
    [InlineData(ImportedApiProtocol.GraphQl)]
    public async Task An_Events_or_GraphQL_API_is_never_compared_with_an_OpenAPI_contract(ImportedApiProtocol protocol)
    {
        sources.Import(
            new ImportedApi(ApiIdentity.Of(PaymentsApi, "2.4.1"), [PaymentsContracts], []) { ImportedAt = FirstPass, Protocol = protocol },
            Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));

        await Pass(FirstPass);

        Assert.Equal(1, sources.PullRequestListings);
        Assert.Equal(1, sources.ContractReads);
        Assert.Empty((await PageOf(PaymentsApi)).Comparisons);
    }

    /// <summary>Its page says that its versions are not compared, not that it is a first one; its forge is never read.</summary>
    [Fact]
    public async Task A_gRPC_service_is_never_compared_and_its_page_says_so()
    {
        sources.Import(
            new ImportedApi(ApiIdentity.Of(PaymentsApi, "2.4.1"), [PaymentsContracts], []) { ImportedAt = FirstPass, Protocol = ImportedApiProtocol.Grpc },
            Reference(PaymentsApi, "2.4.1"));
        sources.Open(PaymentsContracts, 42, "a1b2c3d", "acme-payments.yaml", Reference(PaymentsApi, "3.0.0"));

        await Pass(FirstPass);

        Assert.Equal((0, 0), (sources.PullRequestListings, sources.ContractReads));
        var page = await PageOf(PaymentsApi);
        Assert.Equal((true, false, 0), (page.Grpc, page.FirstVersion, page.Comparisons.Count));
    }

    [Fact]
    public async Task The_page_of_an_API_the_catalogue_does_not_hold_is_empty()
    {
        Import(PaymentsApi, "2.4.1", Reference(PaymentsApi, "2.4.1"));
        await Pass(FirstPass);

        var page = (await PageOf("unknown-api"));

        Assert.Empty(page.Comparisons);
        Assert.False(page.FirstVersion);
        Assert.Null(page.ImportedAt);
    }

    private const string RefundsGet = """
          /refunds/{refundId}:
            get:
              operationId: refunds.get
              responses:
                '200':
                  description: The refund.
        """;

    private static string CancelWith(string properties) => $$"""

          /refunds/{refundId}/cancel:
            delete:
              responses:
                '200':
                  description: The refund cancelled.
                  content:
                    application/json:
                      schema:
                        type: object
                        required: {{properties}}
                        properties:
                          id:
                            type: string
                          reason:
                            type: string
        """;

    private static string Refunds(string version, string paths) => $"""
        openapi: 3.0.3
        info:
          title: acme-payments
          version: "{version}"
        paths:
        {paths}
        """;

    private static string OfGeo(string version) => Reference(PaymentsApi, version).Replace(PaymentsApi, GeoApi, StringComparison.Ordinal);

    private void Import(string name, string version, string contract) =>
        sources.Import(new ImportedApi(ApiIdentity.Of(name, version), [PaymentsContracts], []) { ImportedAt = FirstPass }, contract);

    private async Task Pass(DateTimeOffset at)
    {
        clock.Now = at;
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private Task<ApiChangesViewModel> PageOf(string name) => readChanges.HandleAsync(new ReadApiChangesQuery(new ApiName(name)), TestContext.Current.CancellationToken);

    private async Task<List<string>> Compared(string name) =>
        [.. (await PageOf(name)).Comparisons.Select(comparison => $"{comparison.CurrentVersion} → {comparison.ProposedVersion}")];

    private static string Reference(string name, string version) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ApiChanges", "reference", $"{name}-{version}.yaml"));
}
