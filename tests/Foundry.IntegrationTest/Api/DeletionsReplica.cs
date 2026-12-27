using System.Net;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Forges;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The deletions of the APIs from the catalogue (A2.9) on one <see cref="AssignmentsReplica"/>, whose api-paiement belongs to paiements and
/// is open to Lumen Bank, with an SDK repository of its own. The journey below reads the same in every storage mode.
/// </summary>
internal static class DeletionsReplica
{
    internal const string Route = "/api/admin/deleted-apis";
    internal const string Api = ClaimsReplica.Stock;

    private static readonly string[] Lumen = ["lumen-bank"];

    internal static async Task SeedDeletableAsync(this AssignmentsReplica replica)
    {
        await replica.SeedClaimsAsync();
        await replica.AssignAsync(Api);
        await replica.SendAsync(HttpMethod.Post, "/api/admin/partner-companies", AssignmentsReplica.Administrator,
            new { name = "Lumen Bank", issuer = "https://id.lumenbank.example", administrator = "ana.silva@lumenbank.example" });
        await replica.GiveInesAsync();
        var (opened, _) = await replica.SendAsync(HttpMethod.Put, $"/api/portal/apis/{Api}/partners/lumen-bank", "GRP-INES");
        Assert.Equal(HttpStatusCode.OK, opened);
        await replica.Services.GetRequiredService<ISdkRepositoryWriterGateway>().RecordAsync(new SdkRepositoryId(Guid.NewGuid()),
            new SdkRepository(new SdkTarget(new ApiName(Api), ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, EnterpriseServer.SdkRepository)), TestContext.Current.CancellationToken);
    }

    internal static Task<(HttpStatusCode Status, JsonElement Body)> DeleteAsync(this AssignmentsReplica replica, string person = "nadia") =>
        replica.AsAsync(person, HttpMethod.Post, Route, new { api = Api, confirmed = Lumen });

    internal static Task<(HttpStatusCode Status, JsonElement Body)> RestoreAsync(this AssignmentsReplica replica, string person = "nadia") =>
        replica.AsAsync(person, HttpMethod.Delete, $"{Route}?api={Api}", new { confirmed = Lumen });

    /// <summary>The API leaves the catalogue at once, a new version imported does not bring it back, and it comes back restored with its team and its partner.</summary>
    internal static async Task DeleteThenRestoreAsync(this AssignmentsReplica replica)
    {
        var (deleted, list) = await replica.DeleteAsync();
        Assert.Equal((HttpStatusCode.OK, "1.0.0", "nadia"), (deleted, Assert.Single(list.GetProperty("deleted").EnumerateArray()).GetProperty("version").GetString(),
            list.GetProperty("decisions")[0].GetProperty("person").GetString()));
        Assert.Equal(["api-facture"], await replica.ShownAsync());

        await replica.ImportsAsync("2.1.0");
        var (_, after) = await replica.AsAsync("nadia", HttpMethod.Get, Route);
        var held = Assert.Single(after.GetProperty("deleted").EnumerateArray());
        Assert.Equal((Api, "2.1.0", """["paiements"]""", """[{"company":"lumen-bank","name":"Lumen Bank"}]"""), (held.GetProperty("api").GetString(), held.GetProperty("version").GetString(),
            held.GetProperty("teams").GetRawText(), held.GetProperty("partners").GetRawText()));
        Assert.Equal(["api-facture"], await replica.ShownAsync());

        var (twice, refusal) = await replica.DeleteAsync();
        var (restored, _) = await replica.RestoreAsync();
        var (again, unknown) = await replica.RestoreAsync();
        Assert.Equal((HttpStatusCode.Conflict, "ApiAlreadyDeleted"), (twice, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NotFound, "ApiNotDeleted"), (restored, again, Proposals.Refusal(unknown)));
        Assert.Equal(["api-facture", Api], await replica.ShownAsync());
        var (opened, partners) = await replica.SendAsync(HttpMethod.Get, $"/api/portal/apis/{Api}/partners", "GRP-INES");
        Assert.Equal(HttpStatusCode.OK, opened);
        Assert.Contains("lumen-bank", partners.GetRawText(), StringComparison.Ordinal);
    }

    internal static async Task<IReadOnlyList<string?>> ShownAsync(this AssignmentsReplica replica)
    {
        var (_, catalogue) = await replica.AsAsync("claire", HttpMethod.Get, "/api/portal/catalogue?scope=all");
        return [.. catalogue.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("name").GetString()).Order(StringComparer.Ordinal)];
    }

    /// <summary>A pass that read this version of the API in Microcks.</summary>
    private static async Task ImportsAsync(this AssignmentsReplica replica, string version)
    {
        var store = replica.Services.GetRequiredService<ICatalogueStoreGateway>();
        var kept = (await store.ReadAsync(TestContext.Current.CancellationToken))!;
        await store.WriteAsync(InternalCatalogue.Of([.. kept.Entries.Where(entry => entry.Api.Identity.Name.Value != Api),
            new CatalogueEntry(new ServedApi(ApiIdentity.Of(Api, version), ApiProtocol.Rest), kept.Entries.Named(new ApiName(Api))!.Import)], DateTimeOffset.UtcNow), TestContext.Current.CancellationToken);
    }
}
