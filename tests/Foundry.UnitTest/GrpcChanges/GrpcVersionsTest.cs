using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.EventChanges;
using Foundry.UnitTest.GraphQlChanges;
using Foundry.UnitTest.ReleaseCalendar;

namespace Foundry.UnitTest.GrpcChanges;

/// <summary>
/// The version of a gRPC service is in its package: which service is the next version of which, by their names alone, what a pass compares
/// of a pull request that touches several of them, and how the catalogue keeps the name of the version proposed.
/// </summary>
public sealed class GrpcVersionsTest : IDisposable
{
    private const string V1 = "acme.pay.v1.Pay";
    private const string V2 = "acme.pay.v2.Pay";
    private const string V3 = "acme.pay.v3.Pay";
    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/pay-contracts");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-grpc-versions-").FullName;
    private readonly ProposedVersionSources sources = new();
    private readonly HeldServices services = new();
    private readonly PassTime clock = new();

    public GrpcVersionsTest() => sources.Bind(new TeamBinding(new TeamSpaceId("payments-team"), new RepositoryScope(Forge.GitHub, Repository.Value)));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Theory]
    [InlineData(V2, V1, true)]
    [InlineData(V1, V2, false)]
    [InlineData(V1, V1, false)]
    [InlineData("acme.pay.v10.Pay", "acme.pay.v9.Pay", true)]
    [InlineData("acme.pay.v1.Pay", "acme.pay.v1beta2.Pay", true)]
    [InlineData("acme.pay.v1beta1.Pay", "acme.pay.v1alpha9.Pay", true)]
    [InlineData("acme.pay.v1beta2.Pay", "acme.pay.v1beta1.Pay", true)]
    [InlineData("acme.pay.v1beta1.Pay", "acme.pay.v1beta.Pay", true)]
    [InlineData("acme.pay.v2alpha1.Pay", "acme.pay.v1.Pay", true)]
    [InlineData("v2.Pay", "v1.Pay", true)]
    [InlineData("acme.pay.v2.Payout", V1, false)]
    [InlineData("acme.bill.v2.Pay", V1, false)]
    [InlineData("other.acme.pay.v2.Pay", V1, false)]
    [InlineData("acme.pay.v2test.Pay", V1, false)]
    [InlineData("acme.pay.xv2.Pay", V1, false)]
    [InlineData("acme.pay.v2.Pay", "acme.pay.Pay", false)]
    [InlineData("acme.pay.v2.Pay", "acme.pay.core.Pay", false)]
    [InlineData("acme.pay.v9999999999.Pay", V1, false)]
    [InlineData("Pay", "Pay", false)]
    public void A_service_is_a_later_version_by_its_name_alone(string service, string other, bool later) =>
        Assert.Equal(later, new GrpcServiceName(service).IsLaterThan(new GrpcServiceName(other)));

    [Theory]
    [InlineData(V1, V2, V2)]
    [InlineData(V1, V3 + " " + V2, V2)]
    [InlineData(V1, V2 + " " + V3, V2)]
    [InlineData(V1 + " " + V2, V3, null)]
    [InlineData(V1 + " " + V2, V2, null)]
    [InlineData(V1 + " " + V2, V2, V2, V2)]
    [InlineData(V1, V1, null)]
    [InlineData(V1, "", null)]
    public void The_next_version_is_the_closest_one_the_catalogue_does_not_hold(string held, string declared, string? next, string? proposed = null)
    {
        static IReadOnlyList<GrpcServiceName> Named(string names) => [.. names.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(name => new GrpcServiceName(name))];

        Assert.Equal(next, new GrpcServiceVersions(Named(held), Named(declared)).NextOf(new GrpcServiceName(V1), proposed is null ? null : new GrpcServiceName(proposed))?.Value);
    }

    [Fact]
    public async Task What_breaks_the_version_in_force_is_told_before_the_next_one_which_nobody_calls_yet()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay/v1/pay.proto", Proto(V1, "string a = 2;"));
        sources.AlsoChange(7, "pay/v2/pay.proto", Proto(V2, "string b = 3;"));

        var broken = Assert.Single(await PassAsync());

        Assert.True(broken.Breaks());
        Assert.Null(broken.Versions().ProposedAs);
        Assert.Equal(new ApiName(V2), broken.Versions().LeftAside);
        Assert.Equal(new ApiIdentity(new ApiName(V1), new ApiVersion("v1")), broken.Replayed());
    }

    [Fact]
    public async Task The_next_version_is_told_before_what_breaks_nothing_of_the_version_in_force()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay/v1/pay.proto", Proto(V1, "string a = 1; string b = 2;"));
        sources.AlsoChange(7, "pay/v2/pay.proto", Proto(V2, "string a = 4;"));

        var next = Assert.Single(await PassAsync());

        Assert.Equal((new ApiName(V1), new ApiName(V2), new ApiVersion("v2")), (next.Api(), next.Versions().ProposedAs, next.Versions().Proposed));
        Assert.Equal(new ApiName(V1), next.Versions().LeftAside);
        Assert.Equal(new ApiIdentity(new ApiName(V2), new ApiVersion("v2")), next.Replayed());
        Assert.True(next.Compares(new ApiIdentity(new ApiName(V2), new ApiVersion("v2"))));
        Assert.True(next.Compares(new ApiIdentity(new ApiName(V1), new ApiVersion("v1"))));
        Assert.False(next.Compares(new ApiIdentity(new ApiName(V1), new ApiVersion("v2"))));
    }

    [Theory]
    [InlineData("pay/v1/pay.proto", V1, "string a = 1; string b = 2;")]
    [InlineData("pay/v1/pay.proto", V1, "string a = 2;")]
    [InlineData("pay/v2/pay.proto", V2, "string a = 4;")]
    public async Task A_pull_request_that_touches_one_version_alone_leaves_none_aside(string path, string service, string fields)
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", path, Proto(service, fields));

        Assert.Null(Assert.Single(await PassAsync()).Versions().LeftAside);
    }

    [Fact]
    public async Task A_comparison_kept_as_it_was_tells_the_version_the_pull_request_now_adds()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay/v1/pay.proto", Proto(V1, "string a = 2;"));
        await PassAsync();
        sources.Push(7, "a2", Proto(V1, "string a = 2;"));
        sources.AlsoChange(7, "pay/v2/pay.proto", Proto(V2, "string a = 4;"));

        Assert.Equal(new ApiName(V2), Assert.Single(await PassAsync()).Versions().LeftAside);
    }

    [Fact]
    public async Task A_service_Microcks_no_longer_gives_keeps_its_comparison_and_the_others_of_the_pull_request_are_compared()
    {
        Import(V1, "v1");
        Import("acme.stock.v1.Stock", "v1");
        sources.Open(Repository, 7, "a1", "pay.proto", Proto(V1, "string a = 2;"));
        sources.AlsoChange(7, "stock.proto", Proto("acme.stock.v1.Stock", "string a = 2;"));
        await PassAsync();
        sources.Push(7, "a2", Proto(V1, "string a = 3;"));
        sources.AlsoChange(7, "stock.proto", Proto("acme.stock.v1.Stock", "string a = 3;"));

        await Record.ExceptionAsync(() => ProposedEventPass.Over(sources, ProposedGraphQlPass.Shapes(), new HeldEvents(() => null), clock, null, new SilentAbout(V1, services))
            .HandleAsync(new ProjectCatalogueCommand(PassId.New()), Token));

        Assert.Equal(
            [(V1, "a1"), ("acme.stock.v1.Stock", "a2")],
            (await sources.ReadAsync(Token))!.Comparisons.Select(comparison => (comparison.Api().Value, comparison.Subject.PullRequest.Head.Commit.Text)).Order());
    }

    [Fact]
    public async Task A_proto_file_is_one_whatever_the_case_of_its_extension()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay/v1/pay.PROTO", Proto(V1, "string a = 2;"));

        Assert.True(Assert.Single(await PassAsync()).Breaks());
    }

    [Fact]
    public async Task A_REST_API_named_as_a_later_package_would_be_is_still_a_first_version()
    {
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of("acme.shop.v1.Cart", "1.0"), [Repository], []));
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of("acme.shop.v2.Cart", "1.0"), [Repository], []));
        await PassAsync();

        Assert.True((await PageAsync("acme.shop.v2.Cart")).FirstVersion);
    }

    [Fact]
    public async Task The_version_left_aside_is_kept_and_not_named_once_hidden()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay/v1/pay.proto", Proto(V1, "string a = 2;"));
        sources.AlsoChange(7, "pay/v2/pay.proto", Proto(V2, "string b = 3;"));
        var comparisons = await PassAsync();
        await Store().WriteAsync(InternalCatalogue.Of(CatalogueEntries.None, new CataloguePass(clock.Now, comparisons)), Token);

        Assert.Equal(new ApiName(V2), Assert.Single((await Store().ReadAsync(Token))!.Comparisons).Versions().LeftAside);
        Assert.Null(Assert.Single(comparisons.Except(new HashSet<ApiName> { new(V2) })).Versions().LeftAside);
        Assert.Equal(new ApiName(V2), Assert.Single(comparisons.Except(new HashSet<ApiName> { new(V3) })).Versions().LeftAside);
    }

    [Fact]
    public async Task Another_change_of_the_next_version_once_Microcks_holds_it_is_compared_with_that_version()
    {
        Import(V1, "v1");
        Import(V2, "v2");
        sources.Open(Repository, 7, "a1", "pay/v2/pay.proto", Proto(V2, "string a = 4;"));

        Assert.Equal((new ApiName(V2), null), (Assert.Single(await PassAsync()) is var only ? (only.Api(), only.Versions().ProposedAs) : default));
    }

    [Fact]
    public async Task A_pull_request_whose_files_are_none_of_the_service_or_change_nothing_of_it_proposes_nothing()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "readme.proto", "syntax = \"proto3\"; package acme.docs; message Page { }");
        sources.Open(Repository, 8, "b1", "pay/v1/pay.PROTO", Proto(V1, "string a = 1; // note\n"));

        Assert.Empty(await PassAsync());
    }

    [Fact]
    public async Task The_files_of_one_service_that_cannot_be_read_never_keep_those_of_another_from_being_compared()
    {
        Import(V1, "v1");
        Import("acme.stock.v1.Stock", "v1");
        sources.Open(Repository, 7, "a1", "pay.proto", Proto(V1, "string a = ;"));
        sources.AlsoChange(7, "stock.proto", Proto("acme.stock.v1.Stock", "string a = 5;"));

        var kept = (await PassAsync()).ToDictionary(comparison => comparison.Api().Value);

        Assert.True(kept[V1].Outcome.Findings.Operations.Unavailable);
        Assert.True(kept["acme.stock.v1.Stock"].Breaks());
    }

    [Fact]
    public async Task A_service_whose_name_is_too_long_never_keeps_the_others_of_the_pull_request_from_being_compared()
    {
        Import(V1, "v1");
        Import("acme.stock.v1.Stock", "v1");
        sources.Open(Repository, 7, "a1", "stock.proto", Proto("acme.stock.v1.Stock", "string a = 5;"));
        sources.AlsoChange(7, "long.proto", Proto("acme.pay.v1." + new string('P', 501), "string a = 5;"));
        sources.AlsoChange(7, "pay.proto", Proto(V1, "string a = 6;"));

        Assert.Equal([V1, "acme.stock.v1.Stock"], (await PassAsync()).Where(comparison => comparison.Breaks()).Select(comparison => comparison.Api().Value).Order());
    }

    // Each of its messages is led to by each of its methods: the bound of the names the catalogue keeps is that of a GraphQL schema.
    [Fact]
    public async Task A_service_whose_messages_are_led_to_by_too_many_methods_is_not_classified()
    {
        static string Woven(string type) => "syntax = \"proto3\"; package acme.pay.v1; service Pay {" + string.Concat(Enumerable.Range(0, 400).Select(one => $" rpc M{one} (T0) returns (T0);"))
            + " }\n" + string.Concat(Enumerable.Range(0, 400).Select(one => $"message T{one} {{ {type} a = 1; T{(one + 1) % 400} next = 2; }}\n"));

        Import(V1, "v1");
        services.Hold(V1, Woven("int32"));
        sources.Open(Repository, 7, "a1", "pay.proto", Woven("string"));

        var operations = Assert.Single(await PassAsync()).Outcome.Findings.Operations;

        Assert.True(operations.Unavailable);
        Assert.Empty(operations);
    }

    // A team subscribes to « Do »: the change of the method itself and that of a message it uses both reach it.
    [Fact]
    public async Task A_method_is_kept_by_the_name_a_team_subscribes_to_and_a_message_with_the_methods_that_use_it()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay.proto", Proto(V1, "string a = 5;").Replace("returns (In)", "returns (stream In)", StringComparison.Ordinal));

        var names = Assert.Single(await PassAsync()).ChangedOperations().ToDictionary(name => name.Key.Value);

        Assert.Equal("Do", names["METHOD Do"].Shown());
        Assert.Equal(("In", "Do"), (names["MESSAGE In"].Shown(), Assert.Single(names["MESSAGE In"].Identifier!.Others)));
    }

    [Fact]
    public async Task A_service_Microcks_gives_no_proto_file_of_is_not_compared()
    {
        Import(V1, "v1");
        services.Hold(V1);
        sources.Open(Repository, 7, "a1", "pay.proto", Proto(V1, "string a = 5;"));

        Assert.Empty(await PassAsync());
    }

    [Fact]
    public async Task The_name_of_the_version_proposed_is_kept_and_a_comparison_kept_before_it_reads_as_one_without()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay/v2/pay.proto", Proto(V2, "string a = 4;"));
        var comparisons = await PassAsync();
        await Store().WriteAsync(InternalCatalogue.Of(CatalogueEntries.None, new CataloguePass(clock.Now, comparisons)), Token);
        var document = Path.Combine(directory, ".catalogue", "internal.json");
        Assert.Equal(new ApiName(V2), Assert.Single((await Store().ReadAsync(Token))!.Comparisons).Versions().ProposedAs);

        await File.WriteAllTextAsync(document, System.Text.RegularExpressions.Regex.Replace(await File.ReadAllTextAsync(document, Token), ",\\s*\"proposedApi\":\\s*\"[^\"]*\"", string.Empty), Token);

        Assert.Null(Assert.Single((await Store().ReadAsync(Token))!.Comparisons).Versions().ProposedAs);
        await Store().WriteAsync(InternalCatalogue.Of(CatalogueEntries.None, new CataloguePass(clock.Now, VersionComparisons.Of([ReleaseCalendarComparisons.Proposing("1.0", "2.0")]))), Token);
        Assert.DoesNotContain("proposedApi", await File.ReadAllTextAsync(document, Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_comparison_tells_of_both_services_and_hiding_one_hides_it()
    {
        Import(V1, "v1");
        sources.Open(Repository, 7, "a1", "pay/v2/pay.proto", Proto(V2, "string a = 4;"));
        var comparisons = await PassAsync();

        Assert.All((string[])[V1, V2], name => Assert.Single(comparisons.Telling(new ApiName(name))));
        Assert.Empty(comparisons.Telling(new ApiName(V3)));
        Assert.All((string[])[V1, V2], name => Assert.Empty(comparisons.Except(new HashSet<ApiName> { new(name) })));
        Assert.Single(comparisons.Except(new HashSet<ApiName> { new(V3) }));
    }

    [Fact]
    public async Task The_page_of_a_service_whose_former_version_the_catalogue_holds_is_no_first_version()
    {
        Import(V1, "v1");
        Import(V2, "v2");
        await PassAsync();

        Assert.True((await PageAsync(V1)).FirstVersion);
        Assert.False((await PageAsync(V2)).FirstVersion);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string Proto(string service, string fields)
    {
        var (package, name) = (service[..service.LastIndexOf('.')], service[(service.LastIndexOf('.') + 1)..]);
        return $"syntax = \"proto3\"; package {package}; service {name} {{ rpc Do (In) returns (In); }} message In {{ {fields} }}";
    }

    private void Import(string service, string version)
    {
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of(service, version), [Repository], []) { Protocol = ImportedApiProtocol.Grpc });
        services.Hold(service, Proto(service, "string a = 1;"));
    }

    private async Task<VersionComparisons> PassAsync()
    {
        await ProposedGrpcPass.Over(sources, services, clock).HandleAsync(new ProjectCatalogueCommand(PassId.New()), Token);
        return (await sources.ReadAsync(Token))!.Comparisons;
    }

    private Task<ApiChangesViewModel> PageAsync(string service) =>
        new ReadApiChangesUseCase(sources, new Foundry.UnitTest.Catalogue.NoKeptOperations(), new Foundry.UnitTest.MigrationGuides.KeptReviews(),
            new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), Foundry.UnitTest.Authorization.SignedInUser.MemberOf())
            .HandleAsync(new ReadApiChangesQuery(new ApiName(service)), Token);

    private FileCatalogueStore Store() => new(directory);

    /// <summary>Microcks no longer answers what it holds of one gRPC service.</summary>
    private sealed class SilentAbout(string service, IDesignGrpc others) : IDesignGrpc
    {
        public ValueTask<PublishedGrpcService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            api.Name.Value == service ? throw new MicrocksUnavailableException() : others.ServiceOfAsync(api, cancellationToken);

        public ValueTask<IReadOnlyList<GrpcMethodMock>?> MocksOfAsync(ApiIdentity api, string? descriptor, CancellationToken cancellationToken) =>
            others.MocksOfAsync(api, descriptor, cancellationToken);
    }
}
