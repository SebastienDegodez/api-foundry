using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Toolkit.FoundryInstances;

namespace Foundry.IntegrationTest.Cli;

/// <summary>What the command line reads of the lists of an instance that come by pages (#1070).</summary>
public sealed class PagedAnswersTest
{
    private const string Contract = "/api/portal/apis/acme-orders/sdk-repositories/csharp/contract";

    [Fact]
    public async Task Every_guide_of_the_contract_of_an_SDK_is_read()
    {
        using var portal = new LocalAnswers(target => (200, target.EndsWith("&page=2", StringComparison.Ordinal) ? Guide("POST /refunds", 2) : Guide("GET /orders", 1)));
        using var foundry = FoundryInstance.At(portal.Address, null, null, "en");
        var commit = new string('a', 40);

        var described = await new PortalSdkContracts(foundry, (_, _) => null).DescribedAsync(new SdkTarget(new ApiName("acme-orders"), ClientLanguage.OfSdk("csharp")),
            new ContractReference(RepositoryName.Written("acme/orders"), new ContractCommit(commit)), TestContext.Current.CancellationToken);

        Assert.Equal(("acme-orders", "2.0.0"), (described.Api, described.Version));
        Assert.Equal(["GET /orders", "POST /refunds"], described.Guides.Select(guide => guide.Operation));
        var asked = $"GET {Contract}?repository=acme%2Forders&commit={commit}";
        Assert.Equal([asked, asked + "&page=2"], portal.Requests.Select(request => request.Line));
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(1, 1)]
    [InlineData(0, 1)]
    public async Task The_scores_are_read_until_the_last(int total, int read)
    {
        using var portal = new LocalAnswers(target => (200, Score(target.EndsWith("?page=2", StringComparison.Ordinal) ? "second" : "first", total)));
        using var foundry = FoundryInstance.At(portal.Address, null, null, "en");

        var served = await new PortalDiscoverableScores(foundry, TimeSpan.FromSeconds(10)).ServedAsync(TestContext.Current.CancellationToken);

        Assert.Equal((read, read), (served.Count, portal.Requests.Count));
    }

    // A total that never ends, told by a page without row.
    [Fact]
    public async Task A_page_without_row_ends_the_scores()
    {
        using var portal = new LocalAnswers(target => (200, target.Contains("page", StringComparison.Ordinal) ? """{"scores":[],"page":{"number":2,"size":1,"total":9}}""" : Score("first", 9)));
        using var foundry = FoundryInstance.At(portal.Address, null, null, "en");

        var served = await new PortalDiscoverableScores(foundry, TimeSpan.FromSeconds(10)).ServedAsync(TestContext.Current.CancellationToken);

        Assert.Equal((1, 2), (served.Count, portal.Requests.Count));
    }

    private static string Guide(string operation, int number) =>
        $$"""{"api":"acme-orders","version":"2.0.0","repository":"acme/orders","commit":"a","mock":"","guides":[{"operation":"{{operation}}"}],"page":{"size":1,"total":2,"number":{{number}} } }""";

    private static string Score(string api, int total) =>
        $$"""{"scores":[{"api":"{{api}}","agents":{"percent":80,"status":"machine-readable"},"humans":{"percent":80,"status":"machine-readable"} }],"page":{"number":1,"size":1,"total":{{total}} } }""";
}
