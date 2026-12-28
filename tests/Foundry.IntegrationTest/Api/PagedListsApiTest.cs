using System.Net;
using System.Text.Json;
using Foundry.Api.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>The lists that grow without end come by pages, one way for all (#1022).</summary>
public sealed class PagedListsApiTest
{
    private const string Changes = "/api/portal/apis/acme-payments/changes";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 9, 11, 5, 0, TimeSpan.Zero);

    public static TheoryData<string> Lists =>
    [
        Changes,
        "/api/portal/apis/acme-payments/migration-guides",
        "/api/portal/apis/acme-payments/migration-guides/review",
        "/api/partner/apis/acme-payments/changes",
        "/api/consumer-notices",
        "/api/delivered-examples",
        "/api/audits",
        "/api/my-tokens",
        "/api/admin/personal-tokens",
        "/api/admin/team-spaces/payments-team/personal-tokens",
    ];

    [Theory]
    [MemberData(nameof(Lists))]
    public async Task A_page_too_large_is_refused_on_each_list(string list)
    {
        using var host = new FoundryHost();
        using var client = host.CreateClient();

        using var refused = await Get(client, $"{list}?size={Paging.Most + 1}");

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var problem = await ContractApiTest.Body(refused);
        Assert.Equal(("MalformedRequest", "size"), (problem.GetProperty("reason").GetString(), Assert.Single(problem.GetProperty("parameters").EnumerateArray()).GetString()));
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("page=-1", "page")]
    [InlineData("page=first", "page")]
    [InlineData("page=1&page=2", "page")]
    [InlineData("page=99999999999", "page")]
    [InlineData("size=0", "size")]
    public async Task What_is_not_a_page_is_refused(string asked, string field)
    {
        using var host = new FoundryHost();
        using var client = host.CreateClient();

        using var refused = await Get(client, $"/api/audits?{asked}");

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(field, Assert.Single((await ContractApiTest.Body(refused)).GetProperty("parameters").EnumerateArray()).GetString());
    }

    [Theory]
    [InlineData("", 1, 30, 31, 2)]
    [InlineData("?page=2", 2, 30, 1, 1)]
    [InlineData("?page=2&size=10", 2, 10, 21, 12)]
    [InlineData("?page=4&size=10", 4, 10, 1, 1)]
    public async Task The_changes_come_by_pages_the_most_recent_first(string asked, int number, int size, int first, int last)
    {
        using var host = new ManyChangesHost();
        await host.SeedAsync(31, TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Changes + asked);

        var answer = await ContractApiTest.Body(response);
        Assert.Equal(Enumerable.Range(last, first - last + 1).Reverse(), PullRequests(answer));
        Assert.Equal((number, size, 31), PageOf(answer));
    }

    [Theory]
    [InlineData("?page=3")]
    [InlineData("?page=2147483647")]
    public async Task A_page_past_the_last_holds_no_row_and_tells_how_many_there_are(string asked)
    {
        using var host = new ManyChangesHost();
        await host.SeedAsync(31, TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Changes + asked);

        var answer = await ContractApiTest.Body(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(PullRequests(answer));
        Assert.Equal(31, PageOf(answer).Total);
    }

    // The tool get_changes reads this document: it must keep telling every change.
    [Fact]
    public async Task The_document_of_the_agents_still_tells_every_change()
    {
        using var host = new ManyChangesHost();
        await host.SeedAsync(31, TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        using var response = await Get(client, Changes + ".md");

        var document = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.All(Enumerable.Range(1, 31), number => Assert.Contains($"3.{number}.0", document, StringComparison.Ordinal));
    }

    private static IEnumerable<int> PullRequests(JsonElement answer) =>
        answer.GetProperty("comparisons").EnumerateArray().Select(comparison => comparison.GetProperty("pullRequest").GetProperty("number").GetInt32());

    private static (int Number, int Size, int Total) PageOf(JsonElement answer)
    {
        var page = answer.GetProperty("page");
        return (page.GetProperty("number").GetInt32(), page.GetProperty("size").GetInt32(), page.GetProperty("total").GetInt32());
    }

    private static async Task<HttpResponseMessage> Get(HttpClient client, string address)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, "payments-team");
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>The host whose catalogue kept as many versions proposed for acme-payments, one a minute, each by a pull request of its own.</summary>
    private sealed class ManyChangesHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-paged-changes-");

        public Task SeedAsync(int versions, CancellationToken cancellationToken) =>
            new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(CatalogueEntries.Of(
                [new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.4.1"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))], []),
                new CataloguePass(LastPass, VersionComparisons.Of(Enumerable.Range(1, versions).Select(Proposed)))), cancellationToken);

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.microcks.url"] = "http://127.0.0.1:1",
            ["foundry.microcks.timeout"] = "1s",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        private static VersionComparison Proposed(int number) => new(
            new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(number)),
                new PullRequestHead(new Uri($"https://github.com/acme/payments-contracts/pull/{number}"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion($"3.{number}.0")),
                    new ComparisonPrint(new OperationsPrint("print-2.4.1"), new OperationsPrint($"print-3.{number}.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(LastPass.AddMinutes(number)), ChangedOperations.Of([]))));
    }
}
