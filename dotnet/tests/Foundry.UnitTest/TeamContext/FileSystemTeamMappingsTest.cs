using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The section <c>traffic</c> of <c>.foundry/mappings.yaml</c> (E2.4, PRD §10, §14): its entries in file order, each bad
/// one skipped alone, the version as written; no file, no section, an unreadable, too large or foreign file reads as no
/// mapping (§11 Isolation). Java: <c>FileSystemTeamMappingsTest</c> (its traffic part).
/// </summary>
public sealed class FileSystemTeamMappingsTest : IDisposable
{
    private static readonly TeamSpaceId QaTeam = new("qa-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    [Fact]
    public void Reads_the_traffic_entries_in_file_order_skips_each_bad_one_alone_and_keeps_the_version_as_written()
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
            Mappings().Traffic(QaTeam).Values);
    }

    [Fact]
    public void No_file_no_section_or_an_unreadable_file_reads_as_no_traffic_mapping()
    {
        Assert.Empty(Mappings().Traffic(QaTeam).Values);

        Write(QaTeam, "gherkin: {}\n");
        Assert.Empty(Mappings().Traffic(QaTeam).Values);

        Write(QaTeam, "traffic: [ {service: orders-svc\n");
        Assert.Empty(Mappings().Traffic(QaTeam).Values);

        Write(QaTeam, "traffic: orders-svc\n");
        Assert.Empty(Mappings().Traffic(QaTeam).Values);
    }

    [Fact]
    public void A_file_larger_than_one_mebibyte_reads_as_no_traffic_mapping()
    {
        Write(QaTeam, "traffic:\n  - {service: orders-svc, api: Order API, version: \"1.3\"}\n#" + new string('x', 1_048_576));

        Assert.Empty(Mappings().Traffic(QaTeam).Values);
    }

    [Fact]
    public void A_file_linked_out_of_the_team_folder_reads_as_no_traffic_mapping()
    {
        var shop = new TeamSpaceId("shop-team");
        Write(shop, "traffic:\n  - {service: shop-svc, api: Shop API, version: \"1.0\"}\n");
        var foundry = Directory.CreateDirectory(Path.Combine(directory, "qa-team", ".foundry")).FullName;
        File.CreateSymbolicLink(Path.Combine(foundry, "mappings.yaml"), Path.Combine(directory, "shop-team", ".foundry", "mappings.yaml"));

        Assert.Empty(Mappings().Traffic(QaTeam).Values);
        Assert.Single(Mappings().Traffic(shop).Values);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private FileSystemTeamMappings Mappings() => new(directory);

    private void Write(TeamSpaceId teamSpace, string content)
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, teamSpace.Value, ".foundry")).FullName;
        File.WriteAllText(Path.Combine(foundry, "mappings.yaml"), content);
    }
}
