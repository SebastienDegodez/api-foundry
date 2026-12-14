using System.Text;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The section <c>traffic</c> of <c>.foundry/mappings.yaml</c> (E2.4, PRD §10, §14): its entries in file order, each bad
/// one skipped alone, the version as written; no file, no section, an unreadable, too large or foreign file reads as no
/// mapping (§11 Isolation).
/// </summary>
public sealed class FileSystemTeamMappingsTest : IDisposable
{
    private static readonly TeamSpaceId QaTeam = new("qa-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    [Fact]
    public async Task Reads_the_traffic_entries_in_file_order_skips_each_bad_one_alone_and_keeps_the_version_as_written()
    {
        Write(QaTeam, """
            traffic:
              - service: orders-svc
                api: Order API
                version: "1.3"
              - service: checkout-svc
                api: Payment API
              - service: [not, a, name]
                api: Shop API
                version: "1.0"
              - service: " api-pastry "
                api: API Pastry
                version: 2.0
              - not an entry
              - service: claims-svc
                api: {name: Claims API}
                version: "1.0"
              - service: ledger-svc
                api: Ledger API
                version: 1.10
              - service: ~
                api: Null API
                version: "1.0"
            """);

        Assert.Equal(
            [
                new TrafficMapping("orders-svc", ApiIdentity.Of("Order API", "1.3")),
                new TrafficMapping("api-pastry", ApiIdentity.Of("API Pastry", "2.0")),
                new TrafficMapping("ledger-svc", ApiIdentity.Of("Ledger API", "1.10")),
            ],
            (await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);
    }

    [Fact]
    public async Task No_file_no_section_or_an_unreadable_file_reads_as_no_traffic_mapping()
    {
        Assert.Empty((await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);

        Write(QaTeam, "gherkin: {}\n");
        Assert.Empty((await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);

        Write(QaTeam, "traffic: [ {service: orders-svc\n");
        Assert.Empty((await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);

        Write(QaTeam, "traffic: orders-svc\n");
        Assert.Empty((await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);
    }

    [Fact]
    public async Task A_file_larger_than_one_mebibyte_reads_as_no_traffic_mapping()
    {
        Write(QaTeam, "traffic:\n  - {service: orders-svc, api: Order API, version: \"1.3\"}\n#" + new string('x', 1_048_576));

        Assert.Empty((await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);
    }

    [Fact]
    public async Task A_file_of_one_mebibyte_is_read_and_one_byte_more_is_not_even_in_fewer_characters()
    {
        var shop = new TeamSpaceId("shop-team");
        Write(QaTeam, Padded(FileSystemTeamMappings.Largest));
        Write(shop, Padded(FileSystemTeamMappings.Largest + 1));

        Assert.Single((await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);
        Assert.Empty((await Mappings().TrafficAsync(shop, TestContext.Current.CancellationToken)).Values);
    }

    [Fact]
    public async Task A_file_linked_out_of_the_team_folder_reads_as_no_traffic_mapping()
    {
        var shop = new TeamSpaceId("shop-team");
        Write(shop, "traffic:\n  - {service: shop-svc, api: Shop API, version: \"1.0\"}\n");
        var foundry = Directory.CreateDirectory(Path.Combine(directory, "qa-team", ".foundry")).FullName;
        File.CreateSymbolicLink(Path.Combine(foundry, "mappings.yaml"), Path.Combine(directory, "shop-team", ".foundry", "mappings.yaml"));

        Assert.Empty((await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken)).Values);
        Assert.Single((await Mappings().TrafficAsync(shop, TestContext.Current.CancellationToken)).Values);
    }

    [Fact]
    public async Task Reads_the_scenario_references_and_the_step_patterns_in_file_order()
    {
        Write(QaTeam, """
            gherkin:
              scenarios:
                - ref: features/pastry.feature#commander-un-millefeuille
                  operation: GET /pastry/{name}
              steps:
                - pattern: "Claire commande un {name} taille {size}"
                  operation: POST /orders
                - pattern: "Claire paie"
                - operation: POST /payments
            """);

        Assert.Equal(
            new GherkinMappings(
                [new GherkinMapping("features/pastry.feature#commander-un-millefeuille", new OperationKey("GET /pastry/{name}"))],
                [new GherkinMapping("Claire commande un {name} taille {size}", new OperationKey("POST /orders"))]),
            await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task No_file_or_no_section_reads_as_no_Gherkin_mapping()
    {
        Assert.Equal(GherkinMappings.None(), await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));

        Write(QaTeam, "flows: []\n");

        Assert.Equal(GherkinMappings.None(), await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_unreadable_too_large_or_foreign_file_reads_as_no_Gherkin_mapping_and_an_entry_that_is_no_text_is_skipped()
    {
        Write(QaTeam, "gherkin: { steps: [ {pattern: Claire paie\n");
        Assert.Equal(GherkinMappings.None(), await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));

        Write(QaTeam, "gherkin:\n  steps:\n    - {pattern: Claire paie, operation: POST /payments}\n#" + new string('x', 1_048_576));
        Assert.Equal(GherkinMappings.None(), await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));

        Write(QaTeam, """
            gherkin:
              steps:
                - pattern: [Claire, paie]
                  operation: POST /payments
                - pattern: Claire relit le paiement
                  operation: {verb: GET}
                - pattern: "  "
                  operation: GET /payments
                - pattern: Claire paie la commande
                  operation: POST /orders/{orderId}/payments
            """);
        Assert.Equal(
            new GherkinMappings([], [new GherkinMapping("Claire paie la commande", new OperationKey("POST /orders/{orderId}/payments"))]),
            await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));

        var shop = new TeamSpaceId("shop-team");
        Write(shop, "gherkin:\n  steps:\n    - {pattern: Karim achète, operation: POST /carts}\n");
        var own = Path.Combine(directory, "qa-team", ".foundry", "mappings.yaml");
        File.Delete(own);
        File.CreateSymbolicLink(own, Path.Combine(directory, "shop-team", ".foundry", "mappings.yaml"));
        Assert.Equal(GherkinMappings.None(), await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));
        Assert.Single((await Mappings().GherkinAsync(shop, TestContext.Current.CancellationToken)).Steps);
    }

    [Fact]
    public async Task The_asynchronous_members_read_the_same_sections_and_none_without_a_file()
    {
        Assert.Equal(TrafficMappings.None(), await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken));
        Assert.Equal(GherkinMappings.None(), await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));

        Write(QaTeam, """
            traffic:
              - service: orders-svc
                api: Order API
                version: "1.3"
              - service: checkout-svc
                api: Payment API
            gherkin:
              scenarios:
                - ref: features/pastry.feature#commander-un-millefeuille
                  operation: GET /pastry/{name}
              steps:
                - pattern: "Claire paie"
                  operation: POST /payments
            """);

        Assert.Equal(
            new TrafficMappings([new TrafficMapping("orders-svc", ApiIdentity.Of("Order API", "1.3"))]),
            await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken));
        Assert.Equal(
            new GherkinMappings(
                [new GherkinMapping("features/pastry.feature#commander-un-millefeuille", new OperationKey("GET /pastry/{name}"))],
                [new GherkinMapping("Claire paie", new OperationKey("POST /payments"))]),
            await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_file_linked_out_of_the_team_folder_reads_as_no_mapping_asynchronously()
    {
        var shop = new TeamSpaceId("shop-team");
        Write(shop, "gherkin:\n  steps:\n    - {pattern: Karim achète, operation: POST /carts}\n");
        var own = Path.Combine(directory, "qa-team", ".foundry", "mappings.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(own)!);
        File.CreateSymbolicLink(own, Path.Combine(directory, "shop-team", ".foundry", "mappings.yaml"));

        Assert.Equal(GherkinMappings.None(), await Mappings().GherkinAsync(QaTeam, TestContext.Current.CancellationToken));
        Assert.Equal(TrafficMappings.None(), await Mappings().TrafficAsync(QaTeam, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("Traffic")]
    [InlineData("Gherkin")]
    public async Task A_team_space_is_required(string member)
    {
        Func<Task> call = member == "Traffic" ? async () => await Mappings().TrafficAsync(null!, TestContext.Current.CancellationToken) : async () => await Mappings().GherkinAsync(null!, TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<ArgumentNullException>("teamSpaceId", call);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private FileSystemTeamMappings Mappings() => new(directory);

    /// <summary>One traffic entry and a comment of two-byte characters, <paramref name="bytes"/> bytes of UTF-8 in all.</summary>
    private static string Padded(long bytes)
    {
        const string entry = "traffic:\n  - {service: orders-svc, api: Order API, version: \"1.3\"}\n#";
        var left = (int)(bytes - Encoding.UTF8.GetByteCount(entry));
        return entry + new string('é', left / 2) + new string('x', left % 2);
    }

    private void Write(TeamSpaceId teamSpace, string content)
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, teamSpace.Value, ".foundry")).FullName;
        File.WriteAllText(Path.Combine(foundry, "mappings.yaml"), content);
    }
}
