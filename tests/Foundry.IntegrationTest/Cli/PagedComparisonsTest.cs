using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;

namespace Foundry.IntegrationTest.Cli;

/// <summary>What <c>foundry migrate</c> reads of the changes of an API, which come by pages (#1022).</summary>
public sealed class PagedComparisonsTest
{
    private const string Changes = "/api/portal/apis/acme-orders/changes";
    private static readonly ClientMigration Migration = new(ApiIdentity.Of("acme-orders", "2.4.1"), new ApiVersion("3.0.0"));

    [Fact]
    public async Task The_migration_is_found_on_the_last_page()
    {
        using var portal = new LocalAnswers(target => (200, target switch
        {
            Changes => Page("1.0.0", 1),
            Changes + "?page=2" => Page("1.1.0", 2),
            Changes + "?page=3" => Page("2.4.1", 3),
            _ => "{}",
        }));

        var comparisons = await ReadAsync(portal);

        Assert.NotNull(comparisons.Of(Migration));
        Assert.Equal([Changes, Changes + "?page=2", Changes + "?page=3"], portal.Requests.Select(request => request.Line["GET ".Length..]));
    }

    [Theory]
    [InlineData("")]
    [InlineData(""","page":{"number":1,"size":1,"total":1}""")]
    [InlineData(""","page":{"number":1,"size":0,"total":5}""")]
    public async Task One_answer_is_enough_when_it_tells_of_no_other_page(string page)
    {
        using var portal = new LocalAnswers(200, $$"""{"comparisons":[{{Comparison("2.4.1")}}]{{page}}}""");

        var comparisons = await ReadAsync(portal);

        Assert.NotNull(comparisons.Of(Migration));
        Assert.Single(portal.Requests);
    }

    [Fact]
    public async Task A_page_without_a_row_is_the_last_whatever_the_total_told()
    {
        using var portal = new LocalAnswers(200, """{"comparisons":[],"page":{"number":1,"size":1,"total":9000000000000000000}}""");

        await ReadAsync(portal);

        Assert.Single(portal.Requests);
    }

    private static async Task<MigrationComparisons> ReadAsync(LocalAnswers portal)
    {
        using var foundry = FoundryInstance.At(portal.Address, null, null, "en", new CommandFiles(Path.GetTempPath()));
        return await new PortalMigrationSources(foundry, null!).ComparisonsOfAsync(new ApiName("acme-orders"), TestContext.Current.CancellationToken);
    }

    private static string Page(string current, int number) => $$"""{"comparisons":[{{Comparison(current)}}],"page":{"size":1,"total":3,"number":{{number}} } }""";

    private static string Comparison(string current) => $$"""{"currentVersion":"{{current}}","proposedVersion":"3.0.0","state":"merged","unavailable":false,"operations":[]}""";
}
