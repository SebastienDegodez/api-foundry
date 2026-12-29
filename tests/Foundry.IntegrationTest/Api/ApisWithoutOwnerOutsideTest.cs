using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using static Foundry.IntegrationTest.Api.PartnerSecurityTest;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// An API that no team owns, from outside the company (A4.2, NFR-P07), through every route a partner or someone signed out has: from the
/// request after the decision, with no pass of the catalogue in between, each answers as for an API that exists nowhere; and as before
/// once a space owns it again. So does an API deleted from the catalogue (A2.9), until it is restored. In the files of a folder, and in SQLite.
/// </summary>
public sealed class ApisWithoutOwnerOutsideTest : IAsyncLifetime
{
    private const string Invoices = "api-facture";
    private const string Weather = "api-meteo";
    private const string Nowhere = "api-nulle-part";
    private const string Assignments = "/api/admin/api-assignments";
    private const string Deletions = "/api/admin/deleted-apis";

    private static readonly RSA Key = RSA.Create(2048);

    private static readonly string[] Lumen = ["lumen-bank"];

    // « {0} » is the API asked about.
    private static readonly string[] PartnerRoutes =
    [
        "/api/partner/catalogue", "/api/partner/llms.txt", "/api/partner/search?q=facture", "/api/partner/apis/{0}", "/api/partner/apis/{0}/changes",
        "/api/partner/apis/{0}/client-contract", "/api/partner/apis/{0}/operations/GET%20%2Finvoices", "/api/partner/apis/{0}/operations/GET%20%2Finvoices.md",
    ];

    private static readonly string[] PublicRoutes =
        ["/llms.txt", "/api/portal/apis/{0}/context.md", "/api/portal/apis/{0}/operations/GET%20%2Fweather/context.md", "/api/portal/apis/{0}/changes.md"];

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-without-owner-").FullName;
    private PartnerIdentityProvider acme = null!;
    private PartnerIdentityProvider lumen = null!;
    private SecuredHost? host;

    public async ValueTask InitializeAsync()
    {
        acme = await PartnerIdentityProvider.StartAsync([]);
        lumen = await PartnerIdentityProvider.StartAsync(new() { ["sub"] = "marc", ["preferred_username"] = "marc", ["email"] = "marc.roy@lumenbank.example" });
        await File.WriteAllTextAsync(Path.Combine(folder, "client.pem"), Key.ExportPkcs8PrivateKeyPem(), Token);
        await File.WriteAllTextAsync(Path.Combine(folder, "cookie.key"), Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), Token);
    }

    public async ValueTask DisposeAsync()
    {
        host?.Dispose();
        await acme.DisposeAsync();
        await lumen.DisposeAsync();
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_API_whose_assignment_is_withdrawn_answers_outside_as_one_that_exists_nowhere_until_a_space_owns_it_again(string storage)
    {
        await StartAsync(storage);
        using var nadia = Person("Nadia", "foundry-admins");
        await OpenBothAsync(nadia);
        using var marc = Bearer(host!, lumen.Bearer());
        using var nobody = host!.CreateClient();
        var open = await AnswersAsync(marc, PartnerRoutes, Invoices);
        var published = await AnswersAsync(nobody, PublicRoutes, Weather);
        Assert.Contains(Invoices, open[0], StringComparison.Ordinal);
        Assert.StartsWith("OK", open[3], StringComparison.Ordinal);
        Assert.Contains(Weather, published[0], StringComparison.Ordinal);
        Assert.StartsWith("OK", published[1], StringComparison.Ordinal);

        var (asked, refusal) = await WithdrawAsync(nadia, Invoices);
        Assert.Equal((HttpStatusCode.Conflict, "PartnersLoseAccess"), (asked, refusal.GetProperty("reason").GetString()));
        Assert.Contains("Lumen Bank", refusal.GetProperty("parameters")[0].GetString(), StringComparison.Ordinal);
        Assert.Equal(open, await AnswersAsync(marc, PartnerRoutes, Invoices));

        var (withdrawn, _) = await WithdrawAsync(nadia, Invoices, "lumen-bank:" + Invoices);
        var (unpublished, _) = await WithdrawAsync(nadia, Weather);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (withdrawn, unpublished));
        await AnswersAsNowhereAsync(marc, nobody);

        await AssignAsync(nadia, Invoices);
        await AssignAsync(nadia, Weather);

        Assert.Equal(open, await AnswersAsync(marc, PartnerRoutes, Invoices));
        Assert.Equal(published, await AnswersAsync(nobody, PublicRoutes, Weather));
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_API_deleted_answers_outside_as_one_that_exists_nowhere_until_it_is_restored(string storage)
    {
        await StartAsync(storage);
        using var nadia = Person("Nadia", "foundry-admins");
        await OpenBothAsync(nadia);
        using var marc = Bearer(host!, lumen.Bearer());
        using var nobody = host!.CreateClient();
        var open = await AnswersAsync(marc, PartnerRoutes, Invoices);
        var published = await AnswersAsync(nobody, PublicRoutes, Weather);

        using var asked = await nadia.PostAsJsonAsync(Deletions, new { api = Invoices }, Token);
        var refusal = await asked.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal((HttpStatusCode.Conflict, "DeletedApiReadByPartners", """["Lumen Bank"]"""),
            (asked.StatusCode, refusal.GetProperty("reason").GetString(), refusal.GetProperty("parameters").GetRawText()));
        Assert.Equal(open, await AnswersAsync(marc, PartnerRoutes, Invoices));

        using var deleted = await nadia.PostAsJsonAsync(Deletions, new { api = Invoices, confirmed = Lumen }, Token);
        using var unpublished = await nadia.PostAsJsonAsync(Deletions, new { api = Weather }, Token);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (deleted.StatusCode, unpublished.StatusCode));
        await AnswersAsNowhereAsync(marc, nobody);
        await CatalogueModule.PartnerProjectionPassOf(host!.Services)(PassId.New(), Token);
        await AnswersAsNowhereAsync(marc, nobody);

        using var unread = await DeleteAsync(nadia, $"{Deletions}?api={Invoices}");
        using var restored = await DeleteAsync(nadia, $"{Deletions}?api={Invoices}", Lumen);
        using var back = await DeleteAsync(nadia, $"{Deletions}?api={Weather}");
        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.OK, HttpStatusCode.OK), (unread.StatusCode, restored.StatusCode, back.StatusCode));
        Assert.Equal(open, await AnswersAsync(marc, PartnerRoutes, Invoices));
        Assert.Equal(published, await AnswersAsync(nobody, PublicRoutes, Weather));
    }

    [Theory]
    [InlineData(".access", "api-assignments.jsonl")]
    [InlineData(".catalogue", "api-deletions.jsonl")]
    public async Task While_the_journal_of_the_assignments_or_of_the_deletions_cannot_be_read_nothing_is_shown_outside(string context, string journal)
    {
        await StartAsync("file");
        using var nadia = Person("Nadia", "foundry-admins");
        await OpenBothAsync(nadia);
        using var marc = Bearer(host!, lumen.Bearer());
        using var nobody = host!.CreateClient();

        await File.AppendAllTextAsync(Path.Combine(folder, "decisions", context, journal), "{ torn\n", Token);

        await AnswersAsNowhereAsync(marc, nobody);
    }

    [Fact]
    public async Task A_repository_whose_APIs_partners_read_is_detached_once_each_loss_is_confirmed()
    {
        const string Repositories = "/api/admin/team-spaces/payments-team/repositories";
        const string Detachment = Repositories + "?forge=github&repository=acme%2Fshared-api";
        await StartAsync("file");
        using var nadia = Person("Nadia", "foundry-admins");
        using var attached = await nadia.PutAsJsonAsync(Repositories, new { forge = "github", repository = "acme/shared-api" }, Token);
        Assert.Equal(HttpStatusCode.OK, attached.StatusCode);
        await DeclareAndOpenAsync(nadia);
        using var marc = Bearer(host!, lumen.Bearer());
        Assert.Contains(Invoices, (await AnswersAsync(marc, PartnerRoutes, Invoices))[0], StringComparison.Ordinal);

        using var asked = await nadia.DeleteAsync(Detachment, Token);
        var refusal = await asked.Content.ReadFromJsonAsync<JsonElement>(Token);
        using var detached = await DeleteAsync(nadia, Detachment, refusal.GetProperty("parameters")[1].GetString()!);

        Assert.Equal((HttpStatusCode.Conflict, "PartnersLoseAccess", """["api-facture (Lumen Bank)","lumen-bank:api-facture"]"""),
            (asked.StatusCode, refusal.GetProperty("reason").GetString(), refusal.GetProperty("parameters").GetRawText()));
        Assert.Equal(HttpStatusCode.OK, detached.StatusCode);
        Assert.Equal(await AnswersAsync(marc, PartnerRoutes, Nowhere), await AnswersAsync(marc, PartnerRoutes, Invoices));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>api-facture and api-meteo, imported from a repository no space has.</summary>
    private async Task StartAsync(string storage)
    {
        (string, string)[] state = storage == "sqlite" ? [("foundry:storage:mode", "sqlite"), ("foundry:storage:sqlite:path", SqliteState())] : [];
        host = new SecuredHost(acme.Issuer, folder, [("foundry:catalogue:partner-projection-interval", "PT0S"), ("foundry:catalogue:projection-interval", "PT0S"), .. state], null);
        await host.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of([Imported(Invoices), Imported(Weather)], DateTimeOffset.UtcNow), Token);
    }

    private static CatalogueEntry Imported(string api) => new(new ServedApi(ApiIdentity.Of(api, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(),
        new ImportOrigin(new ImportDate(null), new ImportRepositories(null, new ImportingRepositories([new RepositoryName(Forge.GitHub, "acme/shared-api")], [])))));

    private string SqliteState()
    {
        var path = Path.Combine(folder, "state.db");
        using var database = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        database.Open();
        using var schema = database.CreateCommand();
        schema.CommandText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema", "sqlite", "schema.sql"));
        schema.ExecuteNonQuery();
        return path;
    }

    /// <summary>Both APIs assigned to payments-team, then api-facture opened to Lumen Bank and api-meteo made public.</summary>
    private async Task OpenBothAsync(HttpClient nadia)
    {
        await AssignAsync(nadia, Invoices);
        await AssignAsync(nadia, Weather);
        await DeclareAndOpenAsync(nadia);
        using var ines = Person("Inès", "payments-team", "foundry-admins");
        using var made = await ines.PutAsJsonAsync($"/api/portal/apis/{Weather}/visibility", new { visibility = "public" }, Token);
        Assert.Equal(HttpStatusCode.OK, made.StatusCode);
    }

    private async Task DeclareAndOpenAsync(HttpClient nadia)
    {
        await SpaceAdministrators.NameAsync(nadia, "payments-team");
        using var declared = await nadia.PostAsJsonAsync("/api/admin/partner-companies", new { name = "Lumen Bank", issuer = lumen.Issuer, administrator = "marc.roy@lumenbank.example" }, Token);
        using var ines = Person("Inès", "payments-team");
        using var opened = await ines.PutAsync($"/api/portal/apis/{Invoices}/partners/lumen-bank", null, Token);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (declared.StatusCode, opened.StatusCode));
        await CatalogueModule.PartnerProjectionPassOf(host!.Services)(PassId.New(), Token);
    }

    private HttpClient Person(string name, params string[] groups)
    {
        acme.Person = new() { ["sub"] = name, ["preferred_username"] = name, ["client_id"] = "microcks-foundry", ["groups"] = groups };
        return Bearer(host!, acme.Bearer());
    }

    private static async Task AssignAsync(HttpClient nadia, string api)
    {
        using var assigned = await nadia.PutAsJsonAsync(Assignments, new { api, space = "payments-team", confirmed = Lumen }, Token);
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> WithdrawAsync(HttpClient nadia, string api, params string[] confirmed)
    {
        using var answer = await DeleteAsync(nadia, $"{Assignments}?api={api}", confirmed);
        return (answer.StatusCode, await answer.Content.ReadFromJsonAsync<JsonElement>(Token));
    }

    private static async Task<HttpResponseMessage> DeleteAsync(HttpClient nadia, string route, params string[] confirmed)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, route) { Content = JsonContent.Create(new { confirmed }) };
        return await nadia.SendAsync(request, Token);
    }

    /// <summary>Neither API is told outside, and what is asked about one is answered as about an API that exists nowhere.</summary>
    private static async Task AnswersAsNowhereAsync(HttpClient marc, HttpClient nobody)
    {
        var closed = await AnswersAsync(marc, PartnerRoutes, Invoices);
        Assert.Equal(await AnswersAsync(marc, PartnerRoutes, Nowhere), closed);
        Assert.DoesNotContain(closed, answer => answer.Contains(Invoices, StringComparison.Ordinal));
        var unseen = await AnswersAsync(nobody, PublicRoutes, Weather);
        Assert.Equal(await AnswersAsync(nobody, PublicRoutes, Nowhere), unseen);
        Assert.DoesNotContain(unseen, answer => answer.Contains(Weather, StringComparison.Ordinal));
    }

    /// <summary>What each route answers about this API: its status, its headers but the date, and its body, the name asked for left out.</summary>
    private static async Task<IReadOnlyList<string>> AnswersAsync(HttpClient person, string[] routes, string api)
    {
        List<string> answers = [];
        foreach (var route in routes)
        {
            using var answer = await person.GetAsync(route.Replace("{0}", api, StringComparison.Ordinal), Token);
            var headers = answer.Headers.Concat(answer.Content.Headers).Where(header => header.Key != "Date").Select(header => $"{header.Key}: {string.Join(',', header.Value)}").Order(StringComparer.Ordinal);
            var body = await answer.Content.ReadAsStringAsync(Token);
            answers.Add($"{answer.StatusCode}\n{string.Join('\n', headers)}\n{(answer.IsSuccessStatusCode ? body : body.Replace(api, "{0}", StringComparison.Ordinal))}");
        }

        return answers;
    }
}
