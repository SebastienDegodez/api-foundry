using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.IntegrationTest.Cli;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using static Foundry.IntegrationTest.Api.PartnerSecurityTest;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// A partner company exported to a file, withdrawn, imported again and its openings answered by the owner team (FR-601, FR-603,
/// NFR-07), from the routes, the tokens signed by providers the test holds whole; in the files of a folder, and in SQLite.
/// </summary>
public sealed class PartnerCompanyExportTest : IAsyncLifetime
{
    private const string Companies = "/api/admin/partner-companies";
    private const string Export = Companies + "/lumen-bank/export";
    private const string Import = Companies + "/import";
    private const string Payments = "/api/portal/apis/acme-payments/partners";
    private const string Proposal = Payments + "/lumen-bank/proposal";
    private const string Marc = "marc.roy@lumenbank.example";

    private static readonly RSA Key = RSA.Create(2048);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-export-").FullName;
    private readonly FakeTimeProvider clock = new(DateTimeOffset.UtcNow);
    private PartnerIdentityProvider acme = null!;
    private PartnerIdentityProvider lumen = null!;
    private SecuredHost? host;

    public async ValueTask InitializeAsync()
    {
        acme = await PartnerIdentityProvider.StartAsync([]);
        lumen = await PartnerIdentityProvider.StartAsync(new() { ["sub"] = "marc", ["preferred_username"] = "marc", ["email"] = Marc });
        (acme.Clock, lumen.Clock) = (clock, clock);
        await File.WriteAllTextAsync(Path.Combine(folder, "client.pem"), Key.ExportPkcs8PrivateKeyPem(), Token);
        await File.WriteAllTextAsync(Path.Combine(folder, "cookie.key"), Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), Token);
    }

    public async ValueTask DisposeAsync()
    {
        host?.Dispose();
        await acme.DisposeAsync();
        await lumen.DisposeAsync();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_exported_company_comes_back_and_each_team_answers_for_its_API(string storage)
    {
        await StartAsync(storage);
        using var nadia = Person("Nadia", "foundry-admins");
        using var ines = Person("Inès", "payments-team");
        await SpaceAdministrators.NameAsync(nadia, "payments-team");
        await DeclareAsync(nadia);
        using var opened = await ines.PutAsync(Payments + "/lumen-bank", null, Token);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);

        // AC-01: the file, as its published schema says it, nothing kept on the way.
        using var exported = await nadia.GetAsync(Export, Token);
        var file = await exported.Content.ReadAsByteArrayAsync(Token);
        Assert.Equal((HttpStatusCode.OK, "application/json", "no-store", "attachment; filename=\"partner-lumen-bank.json\""),
            (exported.StatusCode, exported.Content.Headers.ContentType!.MediaType, exported.Headers.CacheControl!.ToString(), exported.Content.Headers.GetValues("Content-Disposition").Single()));
        await PublishedDocument.ReadAsync("partner-company", Encoding.UTF8.GetString(file));
        Assert.Equal(["acme-payments"], JsonNode.Parse(file)!["openings"]!.AsArray().Select(api => (string)api!));

        // AC-02: declared again, the opening awaits, the portal is empty.
        await WithdrawAsync(nadia);
        clock.Advance(TimeSpan.FromMinutes(1));
        using var imported = await SendAsync(nadia, file);
        var answer = await imported.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal((HttpStatusCode.OK, "no-store"), (imported.StatusCode, imported.Headers.CacheControl!.ToString()));
        Assert.Equal("""{"name":"Lumen Bank","awaiting":["acme-payments"],"decided":[],"withoutOwner":[],"notFound":[],"unnamed":0}""", answer.GetProperty("imported").GetRawText());
        var listed = await nadia.GetFromJsonAsync<JsonElement>(Companies, Token);
        var row = Assert.Single(listed.GetProperty("companies").EnumerateArray());
        Assert.Equal(("Lumen Bank", "Nadia", Marc), (row.GetProperty("name").GetString(), row.GetProperty("declaredBy").GetString(), row.GetProperty("administrator").GetString()));
        Assert.Equal(3, listed.GetProperty("decisions").GetArrayLength());
        Assert.Equal("""[{"company":"lumen-bank","name":"Lumen Bank","open":false,"awaiting":true}]""", await CompaniesOfAsync(ines));
        clock.Advance(TimeSpan.FromSeconds(2));
        using var marc = Bearer(host!, lumen.Bearer());
        await PassAsync();
        const string Empty = """{"company":"lumen-bank","name":"Lumen Bank","apis":[],"administrator":true,"notices":[]}""";
        Assert.Equal(Empty, await TextAsync(marc, "/api/partner/catalogue"));

        // NFR-07: Marc exports, imports, reads the tab and answers nothing.
        await RefusedToAsync(marc);
        using var tabAsked = await marc.GetAsync(Payments, Token);
        using var answered = await marc.PutAsync(Proposal, null, Token);
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (tabAsked.StatusCode, answered.StatusCode));

        // AC-03: confirmed, an opening as any other; answered again otherwise, refused.
        using var confirmed = await ines.PutAsync(Proposal, null, Token);
        var tab = await confirmed.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal((HttpStatusCode.OK, "opening", "Inès", 2), (confirmed.StatusCode, tab.GetProperty("decisions")[0].GetProperty("kind").GetString(),
            tab.GetProperty("decisions")[0].GetProperty("by").GetString(), tab.GetProperty("decisions").GetArrayLength()));
        Assert.Equal("""[{"company":"lumen-bank","name":"Lumen Bank","open":true,"awaiting":false}]""", tab.GetProperty("companies").GetRawText());
        await PassAsync();
        Assert.Contains("acme-payments", await TextAsync(marc, "/api/partner/catalogue"), StringComparison.Ordinal);
        using var late = await ines.DeleteAsync(Proposal, Token);
        Assert.Equal((HttpStatusCode.Conflict, "PartnerOpeningNotAwaited", "l'ouverture de acme-payments à Lumen Bank n'est plus à confirmer"), await RefusalAsync(late));
    }

    [Fact]
    public async Task A_dismissed_opening_is_traced_and_leaves_the_API_closed()
    {
        await StartAsync("file");
        using var nadia = Person("Nadia", "foundry-admins");
        using var ines = Person("Inès", "payments-team");
        await SpaceAdministrators.NameAsync(nadia, "payments-team");
        using var imported = await SendAsync(nadia, FileOf());
        Assert.Equal(HttpStatusCode.OK, imported.StatusCode);

        using var dismissed = await ines.DeleteAsync(Proposal, Token);

        var tab = await dismissed.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal((HttpStatusCode.OK, "dismissal"), (dismissed.StatusCode, Assert.Single(tab.GetProperty("decisions").EnumerateArray()).GetProperty("kind").GetString()));
        Assert.Equal("""[{"company":"lumen-bank","name":"Lumen Bank","open":false,"awaiting":false}]""", tab.GetProperty("companies").GetRawText());
        var team = await ines.GetFromJsonAsync<JsonElement>("/api/partner-decisions", Token);
        Assert.Equal("dismissal", Assert.Single(team.GetProperty("decisions").EnumerateArray()).GetProperty("kind").GetString());
    }

    // AC-03, A2.2: the right on the API decides, never the space the person works in, which they may only read.
    [Fact]
    public async Task Who_administers_the_owner_space_answers_while_working_in_a_space_they_only_read()
    {
        await StartAsync("file");
        using var nadia = Person("Nadia", "foundry-admins");
        using var ines = Person("Inès", "payments-team", "orders-team");
        await SpaceAdministrators.NameAsync(nadia, "payments-team");
        using var reader = await nadia.PutAsJsonAsync("/api/admin/team-spaces/orders-team/roles", new { kind = "group", name = "orders-team", role = "reader" }, Token);
        using var imported = await SendAsync(nadia, FileOf());
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (reader.StatusCode, imported.StatusCode));
        ines.DefaultRequestHeaders.Add("Foundry-Team-Space", "orders-team");
        using var changed = await ines.PutAsJsonAsync("/api/team-space/setup", new { repository = "orders/orders-api", contractFiles = "api/*.yaml", delivery = "zip" }, Token);
        Assert.Equal((HttpStatusCode.Forbidden, "ReaderMayNotChange"), await ReasonAsync(changed));

        using var dismissed = await ines.DeleteAsync(Proposal, Token);
        using var otherwise = await ines.PutAsync(Proposal, null, Token);

        Assert.Equal(HttpStatusCode.OK, dismissed.StatusCode);
        Assert.Equal((HttpStatusCode.Conflict, "PartnerOpeningNotAwaited"), await ReasonAsync(otherwise));
    }

    // The company is declared by then: whatever fails after, the answer never says it is not.
    [Fact]
    public async Task An_import_written_is_told_as_made_even_when_nothing_can_be_read_after_it()
    {
        await StartAsync("file", losing: true);
        using var nadia = Person("Nadia", "foundry-admins");

        using var imported = await SendAsync(nadia, FileOf());

        Assert.Equal((HttpStatusCode.OK, """{"imported":null}"""), (imported.StatusCode, await imported.Content.ReadAsStringAsync(Token)));
        Assert.Equal("Lumen Bank", Assert.Single(await new FilePartnerCompanyJournal(Path.Combine(folder, "decisions")).ReadAsync(Token)).Declared.Company.Name);
        Assert.Contains(host!.Warnings, warning => warning.Contains("what became of its openings", StringComparison.Ordinal));
        Assert.DoesNotContain(host.Warnings, warning => warning.Contains(Marc, StringComparison.Ordinal));
    }

    // Before the first pass of the catalogue, every opening would be lost without a word.
    [Fact]
    public async Task Nothing_is_exported_nor_imported_before_the_catalogue_is_read()
    {
        await StartAsync("file", read: false);
        using var nadia = Person("Nadia", "foundry-admins");
        await DeclareAsync(nadia);

        using var exported = await nadia.GetAsync(Export, Token);
        using var imported = await SendAsync(nadia, FileOf());

        var refusal = (HttpStatusCode.ServiceUnavailable, "CatalogueNotReadYet", "le catalogue n'a pas encore été lu : réessayez dans quelques minutes");
        Assert.Equal((refusal, refusal), (await RefusalAsync(exported), await RefusalAsync(imported)));
    }

    // AC-05, AC-06: every refusal from the route, and nothing of the file kept nor logged.
    [Fact]
    public async Task A_refused_file_changes_nothing_and_is_neither_kept_nor_logged()
    {
        await StartAsync("file");
        using var nadia = Person("Nadia", "foundry-admins");
        using var ines = Person("Inès", "payments-team");

        async Task<(HttpStatusCode, string?, string?)> RefusedAsync(byte[] file)
        {
            using var refused = await SendAsync(nadia, file);
            return await RefusalAsync(refused);
        }

        const string Unreadable = "ce fichier n'est pas celui d'une entreprise partenaire exportée par Foundry, ou il a été abîmé";
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PartnerFileUnreadable", Unreadable), await RefusedAsync(FileOf()[..^9]));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PartnerFileUnreadable", Unreadable), await RefusedAsync([]));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PartnerFileVersionUnknown", "ce fichier est de la version 7, que cette instance ne lit pas : elle lit la version 1"),
            await RefusedAsync(FileOf(file => file["schemaVersion"] = 7)));
        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "PartnerFileTooLarge", "ce fichier dépasse 256 Kio : ce n'est pas celui d'une entreprise partenaire exportée par Foundry"),
            await RefusedAsync([.. FileOf(), .. Enumerable.Repeat((byte)' ', 256 * 1024)]));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PartnerIssuerReserved", "cet émetteur est réservé à l'interne"),
            await RefusedAsync(FileOf(file => file["company"]!["issuer"] = acme.Issuer)));

        Assert.Empty((await nadia.GetFromJsonAsync<JsonElement>(Companies, Token)).GetProperty("companies").EnumerateArray());
        Assert.DoesNotContain(Directory.GetFiles(folder, "*", SearchOption.AllDirectories), path => File.ReadAllText(path).Contains(Marc, StringComparison.Ordinal));
        Assert.DoesNotContain(host!.Warnings, warning => warning.Contains("lumenbank", StringComparison.Ordinal));

        await RefusedToAsync(ines);
        using var unknown = await nadia.GetAsync(Companies + "/orion/export", Token);
        Assert.Equal((HttpStatusCode.NotFound, "PartnerCompanyUnknown", "aucune entreprise partenaire orion n'est déclarée"), await RefusalAsync(unknown));
    }

    // Two administrators at once: one declares the company, the other is told it is declared; one line in the journal.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_same_file_imported_twice_at_once_declares_one_company(string storage)
    {
        await StartAsync(storage);
        using var nadia = Person("Nadia", "foundry-admins");

        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SendAsync(nadia, FileOf())));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict, HttpStatusCode.Conflict, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        Assert.Single((await nadia.GetFromJsonAsync<JsonElement>(Companies, Token)).GetProperty("decisions").EnumerateArray());
        Array.ForEach(answers, answer => answer.Dispose());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task StartAsync(string storage, bool read = true, bool losing = false)
    {
        (string, string)[] state = storage == "sqlite" ? [("foundry:storage:mode", "sqlite"), ("foundry:storage:sqlite:path", SqliteState())] : [];
        host = new SecuredHost(acme.Issuer, folder, [("foundry:catalogue:partner-projection-interval", "PT0S"), .. state], services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
            if (losing)
            {
                services.Replace(ServiceDescriptor.Singleton<IPartnerCompanyJournalGateway>(_ => new LostOnceWritten(new FilePartnerCompanyJournal(Path.Combine(folder, "decisions")))));
            }
        });
        if (!read)
        {
            return;
        }

        await host.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))],
            clock.GetUtcNow()), Token);
    }

    /// <summary>A database of the state, created by the script of the chart as a platform does.</summary>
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

    private HttpClient Person(string name, params string[] groups)
    {
        acme.Person = new() { ["sub"] = name, ["preferred_username"] = name, ["client_id"] = "microcks-foundry", ["groups"] = groups };
        var client = Bearer(host!, acme.Bearer());
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr");
        return client;
    }

    private async Task RefusedToAsync(HttpClient person)
    {
        using var asked = await person.GetAsync(Export, Token);
        using var sent = await SendAsync(person, FileOf());
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (asked.StatusCode, sent.StatusCode));
    }

    private async Task PassAsync() => await CatalogueModule.PartnerProjectionPassOf(host!.Services)(PassId.New(), Token);

    private async Task DeclareAsync(HttpClient nadia)
    {
        using var declared = await nadia.PostAsJsonAsync(Companies, new { name = "Lumen Bank", issuer = lumen.Issuer, administrator = Marc }, Token);
        Assert.Equal(HttpStatusCode.OK, declared.StatusCode);
    }

    private static async Task WithdrawAsync(HttpClient nadia)
    {
        var row = (await nadia.GetFromJsonAsync<JsonElement>(Companies, Token)).GetProperty("companies")[0];
        using var withdrawn = await nadia.DeleteAsync($"{Companies}/lumen-bank?revision={row.GetProperty("revision").GetString()}", Token);
        Assert.Equal(HttpStatusCode.OK, withdrawn.StatusCode);
    }

    private static async Task<string> CompaniesOfAsync(HttpClient person) => (await person.GetFromJsonAsync<JsonElement>(Payments, Token)).GetProperty("companies").GetRawText();

    /// <summary>The file of Lumen Bank, one API open to it, altered or not.</summary>
    private byte[] FileOf(Action<JsonObject>? alter = null)
    {
        var file = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["company"] = new JsonObject { ["id"] = "lumen-bank", ["name"] = "Lumen Bank", ["address"] = "lumen-bank", ["issuer"] = lumen.Issuer, ["administrator"] = Marc },
            ["openings"] = new JsonArray("acme-payments"),
            ["unnamedOpenings"] = 0,
        };
        alter?.Invoke(file);
        return Encoding.UTF8.GetBytes(file.ToJsonString());
    }

    /// <summary>The file as the page sends it: as it is, its bytes.</summary>
    private static async Task<HttpResponseMessage> SendAsync(HttpClient person, byte[] file)
    {
        using var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return await person.PostAsync(Import, content, Token);
    }

    private static async Task<(HttpStatusCode Status, string? Reason)> ReasonAsync(HttpResponseMessage response)
    {
        var (status, reason, _) = await RefusalAsync(response);
        return (status, reason);
    }

    private static async Task<(HttpStatusCode Status, string? Reason, string? Detail)> RefusalAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        return (response.StatusCode, problem.GetProperty("reason").GetString(), problem.GetProperty("detail").GetString());
    }

    /// <summary>The journal of the companies whose storage is gone right after it kept a decision.</summary>
    private sealed class LostOnceWritten(FilePartnerCompanyJournal journal) : IPartnerCompanyJournalGateway
    {
        private volatile bool lost;

        public Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken) => lost ? throw new IOException("the storage is gone") : journal.ReadAsync(cancellationToken);

        public async Task RecordAsync(PartnerCompanyDecision decision, CancellationToken cancellationToken)
        {
            await journal.RecordAsync(decision, cancellationToken);
            lost = true;
        }
    }
}
