using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What a person confirms to take something away is read in the address of the <c>DELETE</c> (<c>confirmed</c>, once for each), as in its
/// body, which the other tests of these routes send.
/// </summary>
public sealed class ConfirmedInTheAddressApiTest : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-confirmed-api-");
    private readonly AssignmentsReplica replica;

    public ConfirmedInTheAddressApiTest()
    {
        replica = new AssignmentsReplica(folder.FullName);
    }

    public void Dispose()
    {
        replica.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task An_API_deleted_is_restored_then_loses_its_team_once_the_partner_is_confirmed()
    {
        const string Restoring = $"{DeletionsReplica.Route}?api={DeletionsReplica.Api}";
        const string Withdrawing = $"{AssignmentsReplica.Route}?api={DeletionsReplica.Api}";
        await replica.SeedDeletableAsync();
        await replica.DeleteAsync();

        var (unread, _) = await replica.AsAsync("nadia", HttpMethod.Delete, Restoring);
        var (restored, _) = await replica.AsAsync("nadia", HttpMethod.Delete, Restoring + "&confirmed=nordia&confirmed=lumen-bank");
        var (withLoss, _) = await replica.AsAsync("nadia", HttpMethod.Delete, Withdrawing + "&confirmed=lumen-bank");
        var (withdrawn, _) = await replica.AsAsync("nadia", HttpMethod.Delete, Withdrawing + "&confirmed=lumen-bank:" + DeletionsReplica.Api);

        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.OK), (unread, restored));
        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.OK), (withLoss, withdrawn));
    }

    [Fact]
    public async Task A_repository_is_detached_once_the_access_a_partner_loses_is_confirmed()
    {
        const string Repositories = "/api/admin/team-spaces/paiements/repositories";
        const string Detaching = $"{Repositories}?forge=github&repository=acme/lost-api";
        await replica.SeedAsync();
        await replica.AsAsync("nadia", HttpMethod.Put, Repositories, new { forge = "github", repository = "acme/lost-api" });
        await replica.AsAsync("nadia", HttpMethod.Post, "/api/admin/partner-companies", new { name = "Lumen Bank", issuer = "https://id.lumenbank.example", administrator = "ana.silva@lumenbank.example" });
        await replica.GiveInesAsync();
        await replica.SendAsync(HttpMethod.Put, "/api/portal/apis/api-paiement/partners/lumen-bank", "GRP-INES");

        var (unread, _) = await replica.AsAsync("nadia", HttpMethod.Delete, Detaching);
        var (detached, _) = await replica.AsAsync("nadia", HttpMethod.Delete, Detaching + "&confirmed=lumen-bank:api-paiement");

        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.OK), (unread, detached));
    }
}
