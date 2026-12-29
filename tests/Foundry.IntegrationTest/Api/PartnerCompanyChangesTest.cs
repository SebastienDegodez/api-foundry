using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using static Foundry.IntegrationTest.Api.PartnerSecurityTest;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// A partner company changed or withdrawn while its people are signed in (FR-603, NFR-07), on two replicas that share the
/// folder of the state, against providers the test holds whole (<see cref="PartnerIdentityProvider"/>): what is decided on one
/// replica reaches the browser sessions and the bearer tokens of the other within a minute; a company declared again after its
/// withdrawal starts from nothing.
/// </summary>
public sealed class PartnerCompanyChangesTest : IAsyncLifetime
{
    private const string Companies = "/api/admin/partner-companies";
    private const string Lumen = Companies + "/lumen-bank";
    private const string Catalogue = "/api/partner/catalogue";
    private const string Search = "/api/partner/search?q=payments";
    private const string Portals = "/api/partner/portals/";

    private static readonly string[] Administrators = ["foundry-admins", "payments-team"];
    private static readonly string[] LumenGroups = ["partner:lumen-bank"];
    private static readonly RSA Key = RSA.Create(2048);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-changes-").FullName;
    private readonly FakeTimeProvider clock = new(DateTimeOffset.UtcNow);
    private readonly List<SecuredHost> hosts = [];
    private PartnerIdentityProvider acme = null!;
    private PartnerIdentityProvider login = null!;
    private PartnerIdentityProvider sso = null!;

    public async ValueTask InitializeAsync()
    {
        acme = await PartnerIdentityProvider.StartAsync(new() { ["sub"] = "nadia", ["preferred_username"] = "Nadia", ["client_id"] = "microcks-foundry", ["groups"] = Administrators });
        login = await PartnerIdentityProvider.StartAsync(Marc);
        sso = await PartnerIdentityProvider.StartAsync(Lea);
        (acme.Clock, login.Clock, sso.Clock) = (clock, clock, clock);
        await File.WriteAllTextAsync(Path.Combine(folder, "client.pem"), Key.ExportPkcs8PrivateKeyPem(), Token);
        await File.WriteAllTextAsync(Path.Combine(folder, "cookie.key"), Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), Token);
    }

    public async ValueTask DisposeAsync()
    {
        hosts.ForEach(host => host.Dispose());
        await acme.DisposeAsync();
        await login.DisposeAsync();
        await sso.DisposeAsync();
        Directory.Delete(folder, recursive: true);
    }

    // AC-01, AC-06: the administrator is another one within a minute on the other replica; nobody signs in again.
    [Fact]
    public async Task The_administrator_changed_on_one_replica_is_the_one_of_the_other_within_a_minute()
    {
        var (first, second) = (Host(), Host());
        await DeclareAsync(first, login.Issuer);
        using var marc = await SignedInAsync(second);
        login.Person = Lea;
        using var lea = await SignedInAsync(second);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NotFound), (await StatusAsync(marc, Portals + "lumen-bank"), await StatusAsync(lea, Portals + "lumen-bank")));

        var changed = await ChangedAsync(first, form => form with { Administrator = "lea.martin@lumenbank.example" });
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.OK), (await StatusAsync(marc, Portals + "lumen-bank"), await StatusAsync(lea, Portals + "lumen-bank")));
        Assert.Contains("\"administrator\":true", await TextAsync(lea, Catalogue), StringComparison.Ordinal);
        var row = Assert.Single(changed.GetProperty("companies").EnumerateArray());
        Assert.Equal(("lea.martin@lumenbank.example", "Nadia"), (row.GetProperty("administrator").GetString(), row.GetProperty("changedBy").GetString()));
        var decision = changed.GetProperty("decisions")[0];
        Assert.Equal(("change", "Lumen Bank", """[{"subject":"administrator","from":"marc.roy@lumenbank.example","to":"lea.martin@lumenbank.example"}]"""),
            (decision.GetProperty("kind").GetString(), decision.GetProperty("company").GetString(), decision.GetProperty("changes").GetRawText()));
    }

    // AC-02: the sessions and the tokens of the former issuer are over within a minute, whichever replica reads them, and the
    // people sign in at the new one without a restart.
    [Fact]
    public async Task The_former_issuer_opens_nothing_within_a_minute_and_the_new_one_signs_in_without_a_restart()
    {
        var (first, second) = (Host(), Host());
        await DeclareAsync(first, login.Issuer);
        using var marc = await SignedInAsync(second);
        using var agent = Bearer(second, login.Bearer());
        using var near = await SignedInAsync(first);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(agent, Catalogue));

        await ChangedAsync(first, form => form with { Issuer = sso.Issuer, Administrator = "lea.martin@lumenbank.example" });
        var atOnce = await StatusAsync(near, Catalogue);
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(HttpStatusCode.Unauthorized, atOnce);
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(marc, Catalogue), await StatusAsync(agent, Catalogue)));
        using var lea = await SignedInAsync(second);
        Assert.Equal((HttpStatusCode.OK, 1), (await StatusAsync(lea, Portals + "lumen-bank"), sso.Exchanges));
    }

    // AC-02: over is over. An issuer left because it was not safe any more gives back, once put back, neither the sessions nor the
    // tokens of before, whether this replica saw the other issuer or not.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_issuer_put_back_gives_back_neither_a_session_nor_a_token_of_before(bool readMeanwhile)
    {
        var (first, second) = (Host(), Host());
        await DeclareAsync(first, login.Issuer);
        using var marc = await SignedInAsync(second);
        using var idle = await SignedInAsync(second);
        using var agent = Bearer(second, login.Bearer());
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await StatusAsync(marc, Catalogue), await StatusAsync(agent, Catalogue)));

        clock.Advance(TimeSpan.FromSeconds(10));
        await ChangedAsync(first, form => form with { Issuer = sso.Issuer });
        if (readMeanwhile)
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(marc, Catalogue), await StatusAsync(agent, Catalogue)));
        }

        clock.Advance(TimeSpan.FromSeconds(10));
        await ChangedAsync(first, form => form with { Issuer = login.Issuer });
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(idle, Catalogue), await StatusAsync(agent, Catalogue)));
        using var again = await SignedInAsync(second);
        using var after = Bearer(second, login.Bearer());
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await StatusAsync(again, Catalogue), await StatusAsync(after, Catalogue)));
    }

    // AC-04, NFR-07: sessions and tokens over within a minute, the address and the former one those of a company nobody knows.
    [Fact]
    public async Task A_withdrawn_company_has_neither_session_nor_token_within_a_minute_and_answers_as_an_unknown_one()
    {
        var (first, second) = (Host(), Host());
        await DeclareAsync(first, login.Issuer);
        await ChangedAsync(first, form => form with { Address = "lumen-group" });
        using var marc = await SignedInAsync(second);
        using var agent = Bearer(second, login.Bearer());
        using var stranger = Browser(second);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await StatusAsync(agent, Catalogue), await StatusAsync(stranger, Portals + "lumen-bank")));

        var withdrawn = await WithdrawnAsync(first);
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Empty(withdrawn.GetProperty("companies").EnumerateArray());
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(marc, Catalogue), await StatusAsync(agent, Catalogue)));
        foreach (var person in new[] { stranger, marc })
        {
            var unknown = await AnswerAsync(person, Portals + "entreprise-inexistante");
            Assert.StartsWith("404", unknown, StringComparison.Ordinal);
            Assert.Equal((unknown, unknown), (await AnswerAsync(person, Portals + "lumen-bank"), await AnswerAsync(person, Portals + "lumen-group")));
        }

        Assert.Equal(await AnswerAsync(stranger, "/bff/partners/entreprise-inexistante/login"), await AnswerAsync(stranger, "/bff/partners/lumen-bank/login"));
    }

    // Declared again under the same name, by the same issuer: the session, the token and the view of before the withdrawal are
    // no one's, even for a person whose groups still name the company; those of after are read, and see nothing yet.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_company_declared_again_starts_from_nothing(bool readMeanwhile)
    {
        login.Person = new() { ["sub"] = "tom", ["preferred_username"] = "tom", ["email"] = "tom@lumenbank.example", ["groups"] = LumenGroups };
        var (first, second) = (Host(), Host());
        await DeclareAsync(first, login.Issuer);
        await WriteTheViewAsync();
        using var tom = await SignedInAsync(second);
        var before = login.Bearer();
        using var agent = Bearer(second, before);
        Assert.Contains("acme-payments", await TextAsync(agent, Catalogue), StringComparison.Ordinal);
        Assert.Contains("acme-payments", await TextAsync(tom, Catalogue), StringComparison.Ordinal);

        clock.Advance(TimeSpan.FromSeconds(10));
        await WithdrawnAsync(first);
        if (readMeanwhile)
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(tom, Catalogue));
        }

        clock.Advance(TimeSpan.FromSeconds(10));
        await DeclareAsync(first, login.Issuer);
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (await StatusAsync(tom, Catalogue), await StatusAsync(agent, Catalogue)));
        using var again = await SignedInAsync(second);
        using var after = Bearer(second, login.Bearer());
        const string Empty = """{"company":"lumen-bank","name":"Lumen Bank","apis":[],"administrator":false,"notices":[]}""";
        Assert.Equal((Empty, Empty), (await TextAsync(again, Catalogue), await TextAsync(after, Catalogue)));
    }

    // AC-08, AC-09: neither the name nor the address signs anyone out, and the provider still comes back to the same address.
    [Fact]
    public async Task A_name_and_an_address_changed_sign_no_one_out_and_the_former_address_leads_to_the_new_one()
    {
        var (first, second) = (Host(), Host());
        await DeclareAsync(first, login.Issuer);
        using var marc = await SignedInAsync(second);
        using var agent = Bearer(second, login.Bearer());

        await ChangedAsync(first, form => form with { Name = "Lumen Group", Address = "lumen-group" });
        clock.Advance(TimeSpan.FromMinutes(1));

        const string Moved = """{"company":"lumen-bank","name":"Lumen Group","address":"lumen-group","signIn":null}""";
        Assert.Equal((Moved, Moved), (await TextAsync(marc, Portals + "lumen-group"), await TextAsync(marc, Portals + "lumen-bank")));
        Assert.Equal((HttpStatusCode.OK, 1), (await StatusAsync(agent, Catalogue), login.Exchanges));
        using var stranger = Browser(second);
        Assert.Equal("""{"company":"lumen-bank","name":"Lumen Group","address":"lumen-group","signIn":"/bff/partners/lumen-bank/login"}""", await TextAsync(stranger, Portals + "lumen-bank"));
        using var again = await SignedInAsync(second);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(again, Catalogue));
    }

    // A list a minute old answers for no partner: when it cannot be read again, the request fails, and ends no session; the
    // people of the instance go on.
    [Fact]
    public async Task A_replica_that_cannot_read_the_companies_for_a_minute_answers_503_and_ends_no_session()
    {
        var host = Host();
        await DeclareAsync(host, login.Issuer);
        using var marc = await SignedInAsync(host);
        using var agent = Bearer(host, login.Bearer());
        using var nadia = Bearer(host, acme.Bearer());
        var journal = Path.Combine(folder, "decisions", ".catalogue", "partner-companies.jsonl");
        File.Move(journal, journal + ".away");

        // The search reads the view of the company alone: what decides is the list this replica knows.
        clock.Advance(TimeSpan.FromSeconds(59));
        var before = (await StatusAsync(marc, Search), await StatusAsync(agent, Search));
        clock.Advance(TimeSpan.FromSeconds(1));
        var during = (await StatusAsync(marc, Search), await StatusAsync(agent, Search), await StatusAsync(nadia, "/api/traffic"));
        File.Move(journal + ".away", journal);
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), before);
        Assert.Equal((HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK), during);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (await StatusAsync(marc, Search), await StatusAsync(agent, Search)));
    }

    // Two administrators: the second one's form was read before the first one's decision, and overwrites nothing.
    [Fact]
    public async Task A_form_read_before_another_decision_changes_and_withdraws_nothing()
    {
        var host = Host();
        await DeclareAsync(host, login.Issuer);
        using var nadia = Administrator(host);
        var stale = await FormAsync(nadia);
        await ChangedAsync(host, form => form with { Name = "Lumen Group" });

        using var changed = await nadia.PutAsJsonAsync(Lumen, stale with { Administrator = "lea.martin@lumenbank.example" }, Token);
        using var withdrawn = await nadia.DeleteAsync(Lumen + "?revision=" + stale.Revision, Token);
        using var without = await nadia.DeleteAsync(Lumen, Token);

        foreach (var refused in new[] { changed, withdrawn, without })
        {
            Assert.Equal((HttpStatusCode.Conflict, "PartnerCompanyChanged", "Lumen Group a changé depuis que vous l'avez lue : relisez-la puis recommencez"), await RefusalAsync(refused));
        }

        Assert.Equal("marc.roy@lumenbank.example", (await FormAsync(nadia)).Administrator);
    }

    // AC-03, AC-07, AC-10: every refusal, from the route.
    [Fact]
    public async Task What_may_not_be_is_refused_and_nothing_changes()
    {
        var host = Host(("foundry:partners", "norda-bank"), ("foundry:partner:norda-bank:name", "Norda Bank"), ("foundry:partner:norda-bank:issuer", sso.Issuer));
        await DeclareAsync(host, login.Issuer);
        using var nadia = Administrator(host);
        var form = await FormAsync(nadia);
        using var marc = Bearer(host, login.Bearer());

        async Task<(HttpStatusCode, string?, string?)> ChangeAsync(CompanyForm to, string company = "lumen-bank")
        {
            using var refused = await nadia.PutAsJsonAsync($"{Companies}/{company}", to, Token);
            return await RefusalAsync(refused);
        }

        Assert.Equal((HttpStatusCode.Conflict, "PartnerIssuerTaken", "cet émetteur est déjà celui de Norda Bank"), await ChangeAsync(form with { Issuer = sso.Issuer }));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PartnerIssuerReserved", "cet émetteur est réservé à l'interne"), await ChangeAsync(form with { Issuer = acme.Issuer }));
        Assert.Equal((HttpStatusCode.Conflict, "PartnerCompanyAlreadyDeclared", "Norda Bank est déjà une entreprise partenaire"), await ChangeAsync(form with { Name = "Norda Bank" }));
        Assert.Equal((HttpStatusCode.Conflict, "PartnerPortalAddressTaken", "cette adresse est déjà celle de Norda Bank"), await ChangeAsync(form with { Address = "norda-bank" }));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PartnerPortalAddressUnreadable", "l'adresse du portail s'écrit en lettres minuscules sans accent, en chiffres et en tirets"),
            await ChangeAsync(form with { Address = "Lumen Group" }));
        Assert.Equal((HttpStatusCode.Conflict, "PartnerCompanySeeded", "Norda Bank vient des réglages de la plateforme : elle se modifie et se retire là"), await ChangeAsync(form, "norda-bank"));
        Assert.Equal((HttpStatusCode.NotFound, "PartnerCompanyUnknown", "aucune entreprise partenaire orion n'est déclarée"), await ChangeAsync(form, "orion"));
        Assert.Equal((HttpStatusCode.NotFound, "PartnerCompanyUnknown", "aucune entreprise partenaire Lumen Bank n'est déclarée"), await ChangeAsync(form, "Lumen%20Bank"));
        using var seeded = await nadia.DeleteAsync(Companies + "/norda-bank", Token);
        Assert.Equal("PartnerCompanySeeded", (await RefusalAsync(seeded)).Reason);
        using var asMarc = await marc.PutAsJsonAsync(Lumen, form, Token);
        using var byMarc = await marc.DeleteAsync(Lumen + "?revision=" + form.Revision, Token);
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (asMarc.StatusCode, byMarc.StatusCode));
        Assert.Equal(form, await FormAsync(nadia));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Dictionary<string, object> Marc => new() { ["sub"] = "marc", ["preferred_username"] = "marc", ["email"] = "marc.roy@lumenbank.example" };

    private static Dictionary<string, object> Lea => new() { ["sub"] = "lea", ["preferred_username"] = "lea", ["email"] = "lea.martin@lumenbank.example" };

    private SecuredHost Host(params (string Name, string Value)[] settings)
    {
        var host = new SecuredHost(acme.Issuer, folder, [("foundry:catalogue:partner-projection-interval", "PT0S"), .. settings],
            services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock)));
        hosts.Add(host);
        return host;
    }

    private HttpClient Administrator(SecuredHost host)
    {
        var nadia = Bearer(host, acme.Bearer());
        nadia.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr");
        return nadia;
    }

    private async Task DeclareAsync(SecuredHost host, string issuer)
    {
        using var nadia = Administrator(host);
        using var declared = await nadia.PostAsJsonAsync(Companies, new { name = "Lumen Bank", issuer, administrator = "marc.roy@lumenbank.example" }, Token);
        Assert.Equal(HttpStatusCode.OK, declared.StatusCode);
    }

    /// <summary>What the form of Lumen Bank holds now, as the Administration shows it.</summary>
    private static async Task<CompanyForm> FormAsync(HttpClient nadia)
    {
        var listed = await nadia.GetFromJsonAsync<JsonElement>(Companies, Token);
        var row = listed.GetProperty("companies").EnumerateArray().Single(company => company.GetProperty("company").GetString() == "lumen-bank");
        string Of(string property) => row.GetProperty(property).GetString()!;
        return new CompanyForm(Of("name"), Of("address"), Of("issuer"), Of("administrator"), Of("revision"));
    }

    private async Task<JsonElement> ChangedAsync(SecuredHost host, Func<CompanyForm, CompanyForm> change)
    {
        using var nadia = Administrator(host);
        using var changed = await nadia.PutAsJsonAsync(Lumen, change(await FormAsync(nadia)), Token);
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        return await changed.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    private async Task<JsonElement> WithdrawnAsync(SecuredHost host)
    {
        using var nadia = Administrator(host);
        using var withdrawn = await nadia.DeleteAsync(Lumen + "?revision=" + (await FormAsync(nadia)).Revision, Token);
        Assert.Equal(HttpStatusCode.OK, withdrawn.StatusCode);
        return await withdrawn.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    /// <summary>The view a pass wrote for the company of before the withdrawal, one API open to it.</summary>
    private async Task WriteTheViewAsync()
    {
        var views = Directory.CreateDirectory(Path.Combine(folder, "decisions", ".catalogue", "partners")).FullName;
        await File.WriteAllTextAsync(Path.Combine(views, "lumen-bank.json"),
            """{"company":"lumen-bank","apis":[{"name":"acme-payments","version":"1.0.0","verifiedAt":"2027-01-07T10:00:00Z"}]}""", Token);
        // A view shows the APIs a team owns in the catalogue, read again at each request.
        await new FileCatalogueStore(Path.Combine(folder, "decisions")).WriteAsync(InternalCatalogue.Of(
            [new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)))],
            clock.GetUtcNow()), Token);
    }

    private static async Task<HttpClient> SignedInAsync(SecuredHost host)
    {
        var browser = Browser(host);
        using var back = await PartnerIdentityProvider.SignInAsync(browser, "/bff/partners/lumen-bank/login");
        Assert.Equal("/#portal/lumen-bank", back.Headers.Location!.OriginalString);
        return browser;
    }

    /// <summary>All a person may compare of an answer: its status, its headers but the date and the cookies, its body.</summary>
    private static async Task<string> AnswerAsync(HttpClient person, string path)
    {
        using var request = Asked(path, null);
        using var response = await person.SendAsync(request, Token);
        var headers = response.Headers.Concat(response.Content.Headers).Where(header => header.Key is not ("Date" or "Set-Cookie"))
            .Select(header => header.Key + ": " + string.Join(',', header.Value));
        return $"{(int)response.StatusCode}\n{string.Join('\n', headers)}\n{Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync(Token))}";
    }

    private static async Task<(HttpStatusCode Status, string? Reason, string? Detail)> RefusalAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        return (response.StatusCode, problem.GetProperty("reason").GetString(), problem.GetProperty("detail").GetString());
    }

    /// <summary>The form of a company: what it holds, and the decision it was read at.</summary>
    private sealed record CompanyForm(string Name, string Address, string Issuer, string Administrator, string Revision);
}
