using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text.Json;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The openings of an API to a named partner company at the entry point (FR-601, #593, principle 7), with the bearer tokens
/// of two realms of the shared Keycloak: <c>foundry</c>, the internal issuer (Lucas of payments-team, which owns
/// acme-payments; Karim of claims-team), and <c>lumen-bank</c>, the issuer the platform federates for Lumen Bank (Léa, in
/// the groups <c>partner:lumen-bank</c>, <c>payments-team</c> and <c>foundry-admins</c>, so that a partner naming internal
/// groups gains nothing; Tom, of that issuer without the group of his company). The catalogue is the document a last pass
/// kept (acme-payments and acme-orders); Microcks is stopped; the pass of the partner views runs every second, the decisions
/// being kept in the host's shared directory.
/// </summary>
public sealed class PartnerPortalEntryTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Openings = "/api/portal/apis/acme-payments/partners";
    private const string LumenBank = Openings + "/lumen-bank";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly HttpClient Keycloak = new();

    // AC-01: an API is internal by default; the partner sees an empty portal.
    [Fact]
    public async Task Before_any_decision_the_API_is_internal_and_Lea_sees_no_API()
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var lea = await SignedIn(host, "lumen-bank", "lea");

        var tab = await ContractApiTest.Body(await lucas.GetAsync(Openings, Token));
        Assert.True(tab.GetProperty("changeable").GetBoolean());
        Assert.Equal("""[{"company":"lumen-bank","name":"Lumen Bank","open":false,"awaiting":false}]""", tab.GetProperty("companies").GetRawText());
        Assert.Empty(tab.GetProperty("decisions").EnumerateArray());
        await Eventually(() => ApisOf(lea), []);
    }

    // AC-02, Q1, Q4: an administrator of the space of the owner team opens it; the decision is traced with who and when; Léa sees it within the
    // delay of the partner pass, its name, version and the date of the pass, nothing else. AC-05: closing removes it.
    [Fact]
    public async Task Lucas_of_the_owner_team_opens_acme_payments_to_Lumen_Bank_Lea_sees_it_then_no_longer_once_closed()
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var lea = await SignedIn(host, "lumen-bank", "lea");

        using var opened = await lucas.PutAsync(LumenBank, null, Token);
        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        var tab = await ContractApiTest.Body(opened);
        Assert.True(tab.GetProperty("companies")[0].GetProperty("open").GetBoolean());
        var decision = Assert.Single(tab.GetProperty("decisions").EnumerateArray());
        Assert.Equal(("lucas", "lumen-bank", "Lumen Bank", "opening"),
            (decision.GetProperty("by").GetString(), decision.GetProperty("company").GetString(), decision.GetProperty("companyName").GetString(), decision.GetProperty("kind").GetString()));

        await Eventually(() => ApisOf(lea), ["acme-payments"]);
        using var catalogue = await lea.GetAsync("/api/partner/catalogue", Token);
        Assert.Equal("""{"company":"lumen-bank","name":"Lumen Bank","apis":[{"name":"acme-payments","version":"2.3.0","verifiedAt":"2026-12-10T09:00:00+00:00"}],"administrator":false,"notices":[]}""",
            await catalogue.Content.ReadAsStringAsync(Token));
        using var page = await lea.GetAsync("/api/partner/apis/acme-payments", Token);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        using var closed = await lucas.DeleteAsync(LumenBank, Token);
        Assert.Equal(HttpStatusCode.OK, closed.StatusCode);
        Assert.Equal(["closing", "opening"], (await ContractApiTest.Body(closed)).GetProperty("decisions").EnumerateArray().Select(entry => entry.GetProperty("kind").GetString()));
        await Eventually(() => ApisOf(lea), []);
        using var gone = await lea.GetAsync("/api/partner/apis/acme-payments", Token);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);

        // The decision journal of the owner team keeps both decisions; that of another team shows none.
        using var ofPayments = new HttpRequestMessage(HttpMethod.Get, "/api/partner-decisions");
        ofPayments.Headers.Add("Foundry-Team-Space", "payments-team");
        var journal = await ContractApiTest.Body(await lucas.SendAsync(ofPayments, Token));
        Assert.Equal([("acme-payments", "lucas", "Lumen Bank", "closing"), ("acme-payments", "lucas", "Lumen Bank", "opening")],
            journal.GetProperty("decisions").EnumerateArray().Select(entry => (entry.GetProperty("api").GetString(), entry.GetProperty("by").GetString(),
                entry.GetProperty("companyName").GetString(), entry.GetProperty("kind").GetString())));
        using var karim = await SignedIn(host, "foundry", "karim");
        Assert.Empty((await ContractApiTest.Body(await karim.GetAsync("/api/partner-decisions", Token))).GetProperty("decisions").EnumerateArray());
    }

    // AC-03, Q5: an API not open answers the same 404 as one that exists nowhere, byte for byte, and the search finds it no
    // more than a word that names nothing.
    [Fact]
    public async Task An_API_not_open_answers_Lea_exactly_as_an_API_that_exists_nowhere()
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var lea = await SignedIn(host, "lumen-bank", "lea");
        (await lucas.PutAsync(LumenBank, null, Token)).Dispose();
        await Eventually(() => ApisOf(lea), ["acme-payments"]);

        using var notOpen = await lea.GetAsync("/api/partner/apis/acme-orders", Token);
        using var nowhere = await lea.GetAsync("/api/partner/apis/acme-nowhere", Token);

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (notOpen.StatusCode, nowhere.StatusCode));
        var body = await notOpen.Content.ReadAsStringAsync(Token);
        Assert.Equal(body, await nowhere.Content.ReadAsStringAsync(Token));
        Assert.Equal(notOpen.Content.Headers.ContentType, nowhere.Content.Headers.ContentType);
        Assert.Equal("PageNotFound", JsonDocument.Parse(body).RootElement.GetProperty("reason").GetString());
        Assert.DoesNotContain("acme-orders", body, StringComparison.Ordinal);
        var orders = await (await lea.GetAsync("/api/partner/search?q=orders", Token)).Content.ReadAsStringAsync(Token);
        Assert.Equal(await (await lea.GetAsync("/api/partner/search?q=zzz", Token)).Content.ReadAsStringAsync(Token), orders);
        Assert.Equal("""{"results":[],"total":0}""", orders);
        Assert.Contains("acme-payments", await (await lea.GetAsync("/api/partner/search?q=pay", Token)).Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
    }

    // AC-04, principle 7: a partner never reaches an internal route, whatever internal groups its token names; and the
    // portal of a company is refused to anyone else. The agent addresses, open to anyone signed out (A5.2), refuse a signed-in
    // partner the same way, an API that exists or not: neither tells it which internal API exists.
    [Theory]
    [InlineData("GET", "/api/portal/catalogue")]
    [InlineData("GET", "/api/portal/search?q=payments")]
    [InlineData("GET", "/api/portal/apis/acme-payments/operations")]
    [InlineData("GET", "/api/portal/apis/acme-nowhere/operations")]
    [InlineData("GET", Openings)]
    [InlineData("PUT", LumenBank)]
    [InlineData("GET", "/api/portal/apis/acme-payments/partner-masks?operation=POST%20%2Frefunds")]
    [InlineData("GET", "/api/portal/apis/acme-payments/partner-mocks")]
    [InlineData("GET", "/api/portal/apis/acme-nowhere/partner-mocks")]
    [InlineData("GET", "/api/admin/sandbox-repository")]
    [InlineData("PUT", "/api/admin/sandbox-repository")]
    [InlineData("GET", "/api/team-space")]
    [InlineData("GET", "/api/my-team-spaces")]
    [InlineData("GET", "/api/partner-decisions")]
    [InlineData("GET", "/api/admin/ai-providers")]
    [InlineData("GET", "/api/portal/apis/acme-payments/context.md")]
    [InlineData("GET", "/api/portal/apis/acme-nowhere/context.md")]
    [InlineData("GET", "/llms.txt")]
    [InlineData("GET", "/api/portal/apis/acme-payments/client-contract")]
    [InlineData("GET", "/api/portal/apis/acme-payments/contract")]
    [InlineData("GET", "/api/portal/apis/acme-payments/proposed-contract")]
    [InlineData("GET", "/api/portal/apis/acme-payments/changes")]
    [InlineData("GET", "/api/portal/apis/acme-payments/changes.md")]
    [InlineData("GET", "/api/portal/apis/acme-payments/calendar")]
    [InlineData("GET", "/api/portal/apis/acme-payments/recette")]
    [InlineData("GET", "/api/portal/apis/acme-nowhere/recette")]
    [InlineData("DELETE", "/api/portal/apis/acme-payments/recette")]
    [InlineData("GET", "/api/portal/apis/acme-payments/migration-guides")]
    [InlineData("GET", "/api/portal/apis/acme-payments/sdk-repositories")]
    [InlineData("GET", "/api/portal/apis/acme-payments/operations/refunds.create")]
    [InlineData("GET", "/api/portal/apis/acme-payments/operations/refunds.create/context.md")]
    [InlineData("POST", "/api/portal/apis/acme-payments/operations/refunds.create/examples/remboursement-partiel-25-eur/try")]
    public async Task Lea_of_Lumen_Bank_is_refused_every_internal_route(string verb, string path)
    {
        using var host = await StartedHost();
        using var lea = await SignedIn(host, "lumen-bank", "lea");

        using var response = await lea.SendAsync(new HttpRequestMessage(new HttpMethod(verb), path), Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain("acme-payments", await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("foundry", "lucas")]
    [InlineData("lumen-bank", "tom")]
    public async Task The_portal_of_a_partner_company_is_refused_to_anyone_who_is_not_of_it(string realm, string person)
    {
        using var host = await StartedHost();
        using var client = await SignedIn(host, realm, person);

        using var response = await client.GetAsync("/api/partner/catalogue", Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("NotAPartner", (await ContractApiTest.Body(response)).GetProperty("reason").GetString());
    }

    // Q1: only the owner team opens it; a company the platform does not declare is unknown.
    [Fact]
    public async Task Karim_outside_the_owner_team_cannot_open_it_and_no_one_opens_it_to_an_undeclared_company()
    {
        using var host = await StartedHost();
        using var karim = await SignedIn(host, "foundry", "karim");
        using var lucas = await SignedIn(host, "foundry", "lucas");

        using var refused = await karim.PutAsync(LumenBank, null, Token);
        using var unknown = await lucas.PutAsync(Openings + "/orion-credit", null, Token);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("PartnerOpeningReservedToOwnerTeam", (await ContractApiTest.Body(refused)).GetProperty("reason").GetString());
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("PartnerCompanyUnknown", (await ContractApiTest.Body(unknown)).GetProperty("reason").GetString());
        Assert.False((await ContractApiTest.Body(await karim.GetAsync(Openings, Token))).GetProperty("changeable").GetBoolean());
    }

    // A2.2: opening, closing and masking ask « Partners: Manage »: Nadia, a contributor of the owner team, reads which right is missing.
    [Fact]
    public async Task Nadia_a_contributor_of_the_owner_team_reads_the_tab_and_is_refused_the_right_named()
    {
        using var host = await StartedHost();
        using var nadia = await SignedIn(host, "foundry", "nadia");

        using var opening = await nadia.PutAsync(LumenBank, null, Token);
        using var closing = await nadia.DeleteAsync(LumenBank, Token);
        using var masking = await Mask(nadia, """{"operation":"DELETE /methods/{id}","masked":true}""");
        var tab = await ContractApiTest.Body(await nadia.GetAsync(Openings, Token));

        foreach (var refused in (HttpResponseMessage[])[opening, closing, masking])
        {
            Assert.Equal((HttpStatusCode.Forbidden, "PartnersManagementMissing"), (refused.StatusCode, (await ContractApiTest.Body(refused)).GetProperty("reason").GetString()));
        }

        Assert.Equal((false, "payments-team"), (tab.GetProperty("changeable").GetBoolean(), tab.GetProperty("missingRightIn").GetString()));
        Assert.Empty(tab.GetProperty("decisions").EnumerateArray());
    }

    // EP-006-S02 (FR-607, FR-104, FR-201, FR-202, Q1, Q2): once open, Léa reads the page of refunds.create, its Markdown and
    // the index of her portal, each read from the document of Lumen Bank alone: the fields and the verified examples, the
    // review attributed to the owner team; neither the owner, nor the repository, nor the reviewer, nor the traffic, nor an
    // example not verified. An operation of an API not open answers as one that exists nowhere.
    [Fact]
    public async Task Lea_reads_the_page_the_Markdown_and_the_index_of_refunds_create_and_nothing_of_a_team()
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var lea = await SignedIn(host, "lumen-bank", "lea");
        lea.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr");
        (await lucas.PutAsync(LumenBank, null, Token)).Dispose();
        await Eventually(() => ApisOf(lea), ["acme-payments"]);

        using var api = await lea.GetAsync("/api/partner/apis/acme-payments", Token);
        Assert.Equal(
            """{"name":"acme-payments","version":"2.3.0","verifiedAt":"2026-12-10T09:00:00+00:00","operations":[{"operation":"refunds.create","key":"POST /refunds","group":"remboursements"},{"operation":"GET /refunds","key":"GET /refunds","group":"remboursements"},{"operation":"methods.delete","key":"DELETE /methods/{id}","group":null}],"description":null,"license":null}""",
            await api.Content.ReadAsStringAsync(Token));
        using var page = await lea.GetAsync("/api/partner/apis/acme-payments/operations/refunds.create", Token);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var shown = await page.Content.ReadAsStringAsync(Token);
        Assert.Contains("\"examples\":[{\"example\":\"remboursement-partiel-25-eur\",\"kind\":\"nominal\",\"status\":\"201\",\"technique\":\"boundary-values\",\"reviewedAt\":\"2027-01-05T09:00:00+00:00\"}]", shown, StringComparison.Ordinal);
        using var markdown = await lea.GetAsync("/api/partner/apis/acme-payments/operations/refunds.create.md", Token);
        Assert.Equal(("text/markdown", "utf-8"), (markdown.Content.Headers.ContentType?.MediaType, markdown.Content.Headers.ContentType?.CharSet));
        var written = await markdown.Content.ReadAsStringAsync(Token);
        Assert.Contains("technique : valeurs limites", written, StringComparison.Ordinal);
        Assert.Contains("relu par l'équipe propriétaire le 2027-01-05", written, StringComparison.Ordinal);
        using var index = await lea.GetAsync("/api/partner/llms.txt", Token);
        Assert.Equal("text/plain", index.Content.Headers.ContentType?.MediaType);
        Assert.Equal((true, true), (markdown.Headers.CacheControl?.NoStore, index.Headers.CacheControl?.NoStore));
        var indexed = await index.Content.ReadAsStringAsync(Token);
        Assert.Contains("- [refunds.create](/api/partner/apis/acme-payments/operations/refunds.create.md): POST /refunds", indexed, StringComparison.Ordinal);
        Assert.All([shown, written, indexed], text => Assert.All(["payments-team", "payments-contracts", "Inès", "1240", "acme-orders", "remboursement-automatique"],
            landmark => Assert.DoesNotContain(landmark, text, StringComparison.Ordinal)));

        using var notOpen = await lea.GetAsync("/api/partner/apis/acme-orders/operations/orders.create.md", Token);
        using var nowhere = await lea.GetAsync("/api/partner/apis/acme-payments/operations/refunds.cancel", Token);
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (notOpen.StatusCode, nowhere.StatusCode));
        Assert.Equal(await notOpen.Content.ReadAsStringAsync(Token), await nowhere.Content.ReadAsStringAsync(Token));
    }

    // FR-202, Q1: an operation without operationId is named by its verb and path (« GET /refunds »), its « / » escaped in one
    // segment (« %2F »): the link of the index leads to its Markdown, and its page answers under the same name.
    [Fact]
    public async Task Lea_follows_the_link_of_the_index_to_an_operation_without_operationId()
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var lea = await SignedIn(host, "lumen-bank", "lea");
        lea.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr");
        (await lucas.PutAsync(LumenBank, null, Token)).Dispose();
        await Eventually(() => ApisOf(lea), ["acme-payments"]);

        var indexed = await (await lea.GetAsync("/api/partner/llms.txt", Token)).Content.ReadAsStringAsync(Token);
        const string Link = "/api/partner/apis/acme-payments/operations/GET%20%2Frefunds.md";
        Assert.Contains("- [GET /refunds](" + Link + "): GET /refunds", indexed, StringComparison.Ordinal);
        using var markdown = await lea.GetAsync(new Uri(Link, UriKind.Relative), Token);
        Assert.Equal(HttpStatusCode.OK, markdown.StatusCode);
        Assert.Contains("GET /refunds", await markdown.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        using var page = await lea.GetAsync(new Uri("/api/partner/apis/acme-payments/operations/GET%20%2Frefunds", UriKind.Relative), Token);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var shown = await ContractApiTest.Body(page);
        Assert.Equal(("GET /refunds", "GET /refunds"), (shown.GetProperty("operation").GetString(), shown.GetProperty("key").GetString()));
    }

    // Q1: the page, the Markdown and the index of the partner portal need a person of the company: anyone else is refused,
    // and no one reads them without signing in.
    [Theory]
    [InlineData("/api/partner/apis/acme-payments/operations/refunds.create")]
    [InlineData("/api/partner/apis/acme-payments/operations/refunds.create.md")]
    [InlineData("/api/partner/llms.txt")]
    public async Task The_partner_pages_are_refused_to_an_internal_person_and_to_anyone_not_signed_in(string path)
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var anonymous = host.CreateClient();

        using var internalPerson = await lucas.GetAsync(path, Token);
        using var nobody = await anonymous.GetAsync(path, Token);

        Assert.Equal(HttpStatusCode.Forbidden, internalPerson.StatusCode);
        Assert.Equal("NotAPartner", (await ContractApiTest.Body(internalPerson)).GetProperty("reason").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, nobody.StatusCode);
    }

    // EP-006-S03 (FR-602, NFR-07, Q1, Q3): what Lucas masks is out of every surface of Léa by the time he is answered; a
    // masked operation answers byte for byte as one that exists nowhere, its status and its headers too; once lifted, all is back.
    [Fact]
    public async Task What_the_owner_team_masks_is_out_of_every_surface_of_Lea_and_answers_as_what_exists_nowhere()
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var lea = await SignedIn(host, "lumen-bank", "lea");
        lea.DefaultRequestHeaders.AcceptLanguage.ParseAdd("fr");
        (await lucas.PutAsync(LumenBank, null, Token)).Dispose();
        await Eventually(() => ApisOf(lea), ["acme-payments"]);
        const string Operations = "/api/partner/apis/acme-payments/operations/";
        Assert.Contains("\"field\":\"note\"", await Read(lea, "/api/partner/search?q=note"), StringComparison.Ordinal);
        Assert.Contains("\"operation\":\"methods.delete\"", await Read(lea, "/api/partner/search?q=methods.delete"), StringComparison.Ordinal);

        using var operation = await Mask(lucas, """{"operation":"DELETE /methods/{id}","masked":true}""");
        (await Mask(lucas, """{"operation":"POST /refunds","field":{"place":"body","path":"note"},"masked":true}""")).Dispose();
        (await Mask(lucas, """{"operation":"POST /refunds","field":{"place":"response","status":"201","path":"internalRiskScore"},"masked":true}""")).Dispose();
        using var last = await Mask(lucas, """{"operation":"POST /refunds","example":"remboursement-partiel-25-eur","masked":true}""");

        Assert.Equal(HttpStatusCode.OK, operation.StatusCode);
        var masked = (await ContractApiTest.Body(operation)).GetProperty("masks")[0];
        Assert.Equal("""{"mask":{"operation":"DELETE /methods/{id}","name":"methods.delete","field":null,"example":null},"standing":"hiding"}""", masked.GetRawText());
        var decisions = (await ContractApiTest.Body(last)).GetProperty("maskDecisions").EnumerateArray().ToList();
        Assert.Equal(4, decisions.Count);
        Assert.Equal(("lucas", "masking"), (decisions[0].GetProperty("by").GetString(), decisions[0].GetProperty("kind").GetString()));

        foreach (var suffix in (string[])[string.Empty, ".md"])
        {
            Assert.Equal(await Answer(lea, Operations + "methods.purge" + suffix), await Answer(lea, Operations + "methods.delete" + suffix));
            Assert.Equal(await Answer(lea, Operations + "methods.purge" + suffix), await Answer(lea, Operations + "DELETE%20%2Fmethods%2F%7Bid%7D" + suffix));
        }

        Assert.StartsWith("404", await Answer(lea, Operations + "methods.delete"), StringComparison.Ordinal);
        foreach (var term in (string[])["methods.delete", "note", "internalRiskScore"])
        {
            Assert.Equal(await Answer(lea, "/api/partner/search?q=zzz"), await Answer(lea, "/api/partner/search?q=" + term));
        }

        foreach (var surface in (string[])["/api/partner/catalogue", "/api/partner/apis/acme-payments", Operations + "refunds.create", Operations + "refunds.create.md", "/api/partner/llms.txt"])
        {
            var text = await Read(lea, surface);
            Assert.All(["methods", "DELETE", "note", "internalRiskScore", "remboursement-partiel-25-eur"], hidden => Assert.DoesNotContain(hidden, text, StringComparison.Ordinal));
        }

        // The view of the team is the same as before; its journal keeps each decision.
        var page = await Read(lucas, "/api/portal/apis/acme-payments/operations/refunds.create");
        Assert.All(["methods.delete", "note", "remboursement-partiel-25-eur"], shown => Assert.Contains(shown, page, StringComparison.Ordinal));
        Assert.DoesNotContain("internalRiskScore", page, StringComparison.Ordinal);
        using var ofPayments = new HttpRequestMessage(HttpMethod.Get, "/api/partner-decisions");
        ofPayments.Headers.Add("Foundry-Team-Space", "payments-team");
        Assert.Equal(4, (await ContractApiTest.Body(await lucas.SendAsync(ofPayments, Token))).GetProperty("masks").GetArrayLength());

        (await Mask(lucas, """{"operation":"DELETE /methods/{id}","masked":false}""")).Dispose();
        Assert.StartsWith("200", await Answer(lea, Operations + "methods.delete"), StringComparison.Ordinal);
    }

    // FR-602, Q2: a mask is refused to anyone but the owner team, a partner included, on what the contract does not hold, on a
    // field a request requires and on a body that names nothing; none of them masks anything.
    [Fact]
    public async Task A_mask_is_refused_to_another_team_to_a_partner_on_what_does_not_exist_and_on_a_required_field()
    {
        using var host = await StartedHost();
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var karim = await SignedIn(host, "foundry", "karim");
        using var lea = await SignedIn(host, "lumen-bank", "lea");
        const string Operation = """{"operation":"DELETE /methods/{id}","masked":true}""";

        Assert.Equal((HttpStatusCode.Forbidden, "PartnerOpeningReservedToOwnerTeam"), await Refusal(karim, Operation));
        using var partner = await Mask(lea, Operation);
        Assert.Equal(HttpStatusCode.Forbidden, partner.StatusCode);
        Assert.Equal((HttpStatusCode.NotFound, "PartnerMaskTargetUnknown"), await Refusal(lucas, """{"operation":"DELETE /methods","masked":true}"""));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PartnerMaskRequiredField"), await Refusal(lucas, """{"operation":"POST /refunds","field":{"place":"body","path":"amount"},"masked":true}"""));
        foreach (var body in (string[])["{}", """{"operation":"POST /refunds"}""", """{"operation":" ","masked":true}""", """{"operation":"POST /refunds","field":{"place":"response","path":"id"},"masked":true}""",
            """{"operation":"POST /refunds","field":{"path":"id"},"masked":true}""", """{"operation":"POST /refunds","field":{"place":"body"},"masked":true}""",
            """{"operation":"POST /refunds","example":"","masked":true}""", """{"operation":"POST /refunds","field":{"place":"body","path":"note"},"example":"a","masked":true}"""])
        {
            Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), await Refusal(lucas, body));
        }

        // What may be masked in an operation is told to the owner team alone.
        const string Parts = "/api/portal/apis/acme-payments/partner-masks";
        using var parts = await lucas.GetAsync(Parts + "?operation=POST%20%2Frefunds", Token);
        var maskable = await ContractApiTest.Body(parts);
        Assert.Equal("POST /refunds", maskable.GetProperty("operation").GetString());
        Assert.Equal(["remboursement-partiel-25-eur", "remboursement-automatique"], maskable.GetProperty("examples").EnumerateArray().Select(example => example.GetString()));
        Assert.Contains("""{"field":{"place":"body","status":null,"path":"amount"},"required":true}""", maskable.GetProperty("fields").GetRawText(), StringComparison.Ordinal);
        foreach (var (person, query, status, reason) in ((HttpClient, string, HttpStatusCode, string)[])
            [(karim, "?operation=POST%20%2Frefunds", HttpStatusCode.Forbidden, "PartnerOpeningReservedToOwnerTeam"), (lucas, "?operation=POST%20%2Fpurge", HttpStatusCode.NotFound, "PartnerMaskTargetUnknown"),
                (lucas, string.Empty, HttpStatusCode.BadRequest, "MalformedRequest")])
        {
            using var refused = await person.GetAsync(Parts + query, Token);
            Assert.Equal((status, reason), (refused.StatusCode, (await ContractApiTest.Body(refused)).GetProperty("reason").GetString()));
        }

        var tab = await ContractApiTest.Body(await lucas.GetAsync(Openings, Token));
        Assert.Equal((0, 0, 3), (tab.GetProperty("masks").GetArrayLength(), tab.GetProperty("maskDecisions").GetArrayLength(), tab.GetProperty("maskable").GetArrayLength()));
        Assert.Equal(0, (await ContractApiTest.Body(await karim.GetAsync(Openings, Token))).GetProperty("maskable").GetArrayLength());
    }

    // FR-602, A5.2: a partner signed out reads the « public » view as anyone does: what is masked is not there either.
    [Fact]
    public async Task What_is_masked_is_out_of_the_public_view_too()
    {
        using var host = await StartedHost();
        await host.MakePaymentsPublicAsync(Token);
        using var lucas = await SignedIn(host, "foundry", "lucas");
        using var anyone = host.CreateClient();

        (await Mask(lucas, """{"operation":"DELETE /methods/{id}","masked":true}""")).Dispose();
        (await Mask(lucas, """{"operation":"POST /refunds","field":{"place":"body","path":"note"},"masked":true}""")).Dispose();

        var markdown = await Read(anyone, "/api/portal/apis/acme-payments/context.md");
        Assert.Contains("refunds.create", markdown, StringComparison.Ordinal);
        Assert.Contains("amount", markdown, StringComparison.Ordinal);
        Assert.All(["methods", "DELETE", "note"], hidden => Assert.DoesNotContain(hidden, markdown, StringComparison.Ordinal));
    }

    // FR-602, Q4: the pass of the partner views writes the « public » one too: a mask whose own writing never happened (a
    // process stopped right after the decision) is out of it within the interval of that pass, no pass of the catalogue run.
    [Fact]
    public async Task The_pass_of_the_partner_views_leaves_out_of_the_public_view_a_mask_no_request_wrote()
    {
        using var host = await StartedHost();
        await host.MakePaymentsPublicAsync(Token);
        using var anyone = host.CreateClient();
        await Eventually(PublicDeletes, ["methods.delete"]);

        await host.TraceMaskAsync(new OperationKey("DELETE /methods/{id}"), Token);

        await Eventually(PublicDeletes, []);

        async Task<List<string?>> PublicDeletes()
        {
            using var response = await anyone.GetAsync("/api/portal/apis/acme-payments/context.md", Token);
            return (await response.Content.ReadAsStringAsync(Token)).Contains("methods.delete", StringComparison.Ordinal) ? ["methods.delete"] : [];
        }
    }

    private static Task<HttpResponseMessage> Mask(HttpClient person, string body) =>
        person.PutAsync("/api/portal/apis/acme-payments/partner-masks", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Token);

    private static async Task<(HttpStatusCode Status, string? Reason)> Refusal(HttpClient person, string body)
    {
        using var response = await Mask(person, body);
        return (response.StatusCode, (await ContractApiTest.Body(response)).GetProperty("reason").GetString());
    }

    private static async Task<string> Read(HttpClient person, string path)
    {
        using var response = await person.GetAsync(new Uri(path, UriKind.Relative), Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(Token);
    }

    /// <summary>All a partner receives: the status, every header but the date, and the body.</summary>
    private static async Task<string> Answer(HttpClient person, string path)
    {
        using var response = await person.GetAsync(new Uri(path, UriKind.Relative), Token);
        var body = await response.Content.ReadAsStringAsync(Token);
        var headers = response.Headers.Concat(response.Content.Headers).Where(header => header.Key != "Date").OrderBy(header => header.Key, StringComparer.Ordinal);
        return (int)response.StatusCode + "\n" + string.Join('\n', headers.Select(header => header.Key + ": " + string.Join(',', header.Value))) + "\n\n" + body;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<PartnerHost> StartedHost()
    {
        var host = new PartnerHost(Realm("foundry"), Realm("lumen-bank"));
        await host.SeedAsync(Token);
        return host;
    }

    private static async Task<List<string?>> ApisOf(HttpClient partner)
    {
        using var response = await partner.GetAsync("/api/partner/catalogue", Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return [.. (await ContractApiTest.Body(response)).GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("name").GetString())];
    }

    /// <summary>What the partner reads once the pass of the partner views, every second here, wrote it: within 30 seconds.</summary>
    private static async Task Eventually(Func<Task<List<string?>>> read, string[] expected)
    {
        var until = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(30);
        var seen = await read();
        while (!seen.SequenceEqual(expected) && DateTimeOffset.UtcNow < until)
        {
            await Task.Delay(200, Token);
            seen = await read();
        }

        Assert.Equal(expected, seen);
    }

    private string Realm(string realm) => new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/" + realm).ToString();

    private async Task<HttpClient> SignedIn(PartnerHost host, string realm, string person)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenOf(realm, person));
        return client;
    }

    private async Task<string> TokenOf(string realm, string user)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "microcks-foundry",
            ["client_secret"] = "foundry-test-secret",
            ["username"] = user,
            ["password"] = user + "-password",
        });
        using var response = await Keycloak.PostAsync(new Uri(Realm(realm) + "/protocol/openid-connect/token"), form, Token);
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Token));
        return body.RootElement.GetProperty("access_token").GetString()!;
    }

    /// <summary>
    /// The host with OIDC on, Lumen Bank seeded with the issuer of the <c>lumen-bank</c> realm, the pass of the partner views
    /// every second, its shared directory holding the document of the last pass of the catalogue, Microcks stopped.
    /// </summary>
    private sealed class PartnerHost(string realm, string partnerRealm) : WebApplicationFactory<Program>
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-partner-portal-");

        /// <summary>
        /// The last pass of the catalogue: acme-payments of payments-team, from its repository payments-contracts, with a
        /// verified example and one the team's rule accepted, the operations kept of it (one without operationId) with the
        /// traffic counted; and acme-orders. Lucas administers payments-team; Nadia is a contributor of it.
        /// </summary>
        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            await new FileRoleJournal(decisions.FullName).RecordAsync(new TeamSpaceId("payments-team"), new RoleDecisionId(Guid.NewGuid()),
                new RoleDecision(new RoleChange(PersonEmail.Named("lucas@example.test")!, new RoleReplacement(null, SpaceRole.Administrator)), new RoleTrace("Thomas", LastPass)), cancellationToken);
            var payments = ApiIdentity.Of("acme-payments", "2.3.0");
            await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
            [
                new CatalogueEntry(new ServedApi(payments, ApiProtocol.Rest),
                    new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportOrigin(new ImportDate(null), new RepositoryName(Forge.GitHub, "acme/payments-contracts"))))
                    .ExaminedAs(ApiExamples.Of(
                    [
                        Example("remboursement-partiel-25-eur", "boundary-values", new ExampleReviewer("Inès", new DateTimeOffset(2027, 1, 5, 9, 0, 0, TimeSpan.Zero))),
                        Example("remboursement-automatique", "nominal", null),
                    ])),
                Entry("acme-orders", "1.2.0", "orders-team"),
            ], LastPass), cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(payments, new CatalogueOperationDescription(
                [
                    new CatalogueOperation("POST /refunds", "refunds.create", "remboursements",
                    [
                        new CatalogueField("amount", "body", new CatalogueFieldType("integer", null, null, "centimes"), true,
                            new CatalogueFieldRules([], new CatalogueBound("1", false), new CatalogueBound("99999999", false), null, null, null, null, null)),
                        Optional("note", "body"),
                    ]),
                    new CatalogueOperation("GET /refunds", null, "remboursements", []),
                    new CatalogueOperation("DELETE /methods/{id}", "methods.delete", null, []),
                ])
            { Answers = [new CatalogueAnswer("POST /refunds", "201", ["internalRiskScore"])] },
                new OperationsTraffic(LastPass, [new OperationTraffic("POST /refunds", 1240, [new FieldTraffic("amount", 1240)])]), [], cancellationToken);
        }

        /// <summary>acme-payments made public by its owner team, so that anyone signed out reads its Markdown (A5.2).</summary>
        public Task MakePaymentsPublicAsync(CancellationToken cancellationToken) =>
            new FileVisibilityJournal(decisions.FullName).RecordAsync(new ApiName("acme-payments"), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
                new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Public),
                new VisibilityTrace(new VisibilityDecider("Lucas", new TeamSpaceId("payments-team")), LastPass)), cancellationToken);

        /// <summary>A mask traced in the journal, and nothing written after it: what another replica reads of a decision.</summary>
        public Task TraceMaskAsync(OperationKey operation, CancellationToken cancellationToken) =>
            new FilePartnerDecisionJournal(decisions.FullName).RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(
                new PartnerMaskMove(new ApiMask(new ApiName("acme-payments"), new PartnerMask(new MaskedOperation(operation), null)), PartnerMaskKind.Masking),
                new PartnerDecisionTrace(new PartnerDecider("Lucas"), LastPass)), cancellationToken);

        private static CatalogueField Optional(string name, string place) => new(name, place, new CatalogueFieldType("string", null, null, null), false,
            new CatalogueFieldRules([], null, null, null, null, null, null, null));

        private static DeliveredApiExample Example(string name, string technique, ExampleReviewer? reviewer) =>
            new(new ExampleOfOperation(new OperationKey("POST /refunds"), name),
                new ExampleTrace(new ExampleMaking(new ExampleAnswer(technique, "201"), new ValueList<string>(["dictionary"])),
                    new ExampleProof(new ExampleEndorsement(reviewer, LastPass), new ExampleReplay(ReplayOutcome.Passed, LastPass))));

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("foundry:decisions:directory", decisions.FullName);
            builder.UseSetting("foundry:microcks:url", NothingListening());
            builder.UseSetting("foundry:microcks:timeout", "1s");
            builder.UseSetting("foundry:catalogue:partner-projection-interval", "PT1S");
            builder.UseSetting("foundry:partner-issuers:test-network", "true");
            builder.UseSetting("foundry:partners", "lumen-bank");
            builder.UseSetting("foundry:partner:lumen-bank:name", "Lumen Bank");
            builder.UseSetting("foundry:partner:lumen-bank:issuer", partnerRealm);
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", realm);
            // Its people act themselves with their token here, as from the page of Microcks: another token would administer nothing.
            builder.UseSetting("FOUNDRY_OIDC_PERSON_CLIENTS", "microcks-foundry");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        private static CatalogueEntry Entry(string name, string version, string team) =>
            new(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(null)));

        /// <summary>The address of a Microcks that is stopped: a local port nothing listens on.</summary>
        private static string NothingListening()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return "http://127.0.0.1:" + port;
        }
    }
}
