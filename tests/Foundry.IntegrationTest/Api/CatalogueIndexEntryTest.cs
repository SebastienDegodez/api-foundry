using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The index of the catalogue for an agent and the context of an API at the entry point (EP-002-S02, FR-201, FR-202,
/// NFR-02): <c>GET /llms.txt</c> at the root of the portal and the address of the Markdown of acme-payments its entry
/// gives, read by a member of checkout-team, in French. The host reads the documents a last pass kept in its shared
/// directory: 44 APIs, four of them owned by no team, acme-payments of payments-team among them with the summary of its audit and two operations, Microcks at
/// an address where nothing answers. Neither the index nor the Markdown names a private record of payments-team, the
/// detail of its audit or a value of its traffic: the internal view holds none of them.
/// </summary>
public sealed partial class CatalogueIndexEntryTest
{
    private const string Karim = "checkout-team";
    private static readonly DateTimeOffset LastPass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Payments = ApiIdentity.Of("acme-payments", "2.3.0");

    private static readonly string[] PrivateRecords =
    [
        "refundReason : motif métier interne", "ne jamais exposer l'IBAN", "operation-must-have-description", "refund-wording",
        "le champ reason n'a pas de description", "pay_31Fz9c", "2500",
    ];

    // Walking skeleton of S1_L'agent de Karim trouve dans l'index du catalogue une entrée par API de la vue interne, dont celle d'acme-payments qui mène à son Markdown
    [Fact]
    public async Task S1_Walking_skeleton_the_index_at_the_root_of_the_portal_holds_one_entry_per_API_and_leads_to_the_Markdown_of_acme_payments()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, mediaType, index) = await Read(client, "/llms.txt");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("text/plain", mediaType);
        var entries = Entry().Matches(index).Select(entry => (Name: entry.Groups["name"].Value, Address: entry.Groups["address"].Value)).ToList();
        Assert.Equal(44, entries.Count);
        Assert.Equal("/api/portal/apis/acme-payments/context.md", Assert.Single(entries, entry => entry.Name == "acme-payments").Address);
    }

    // AC-04: the entry of acme-payments followed, as the agent of Karim does: the Markdown answers, with the summary of the audit only
    [Fact]
    public async Task The_Markdown_the_entry_of_acme_payments_leads_to_answers_without_any_private_record()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (_, _, index) = await Read(client, "/llms.txt");
        var address = Entry().Matches(index).Single(entry => entry.Groups["name"].Value == "acme-payments").Groups["address"].Value;
        var (status, mediaType, markdown) = await Read(client, address);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("text/markdown", mediaType);
        Assert.Contains("audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20 UTC", markdown, StringComparison.Ordinal);
        Assert.Contains("](/api/portal/apis/acme-payments/operations/refunds.create/context.md)", markdown, StringComparison.Ordinal);
        Assert.All(PrivateRecords, text =>
        {
            Assert.DoesNotContain(text, index, StringComparison.Ordinal);
            Assert.DoesNotContain(text, markdown, StringComparison.Ordinal);
        });
    }

    // A4.2: an API no team owns gives its name, its card line, its protocol and its import date, an Events or a GraphQL API or a gRPC service as a REST one: no operation
    [Theory]
    [InlineData("orphan-events", "Événements", "orders/created")]
    [InlineData("orphan-graph", "GraphQL", "QUERY film")]
    [InlineData("orphan-grpc", "gRPC", "CreateRefund")]
    public async Task The_Markdown_of_an_API_of_another_protocol_no_team_owns_gives_the_facts_of_a_REST_one_and_no_operation(string name, string protocol, string operation)
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var other = await Read(client, $"/api/portal/apis/{name}/context.md");
        var rest = await Read(client, "/api/portal/apis/orphan-rest/context.md");

        Assert.Equal((HttpStatusCode.OK, "text/markdown"), (other.Status, other.MediaType));
        Assert.Contains(name, other.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(operation, other.Text, StringComparison.Ordinal);
        Assert.NotEqual(rest.Text, other.Text);
        Assert.Equal(rest.Text.Replace("orphan-rest", name, StringComparison.Ordinal).Replace("REST", protocol, StringComparison.Ordinal), other.Text);
    }

    // #810 AC-01: without signing in, the index reads the « public » view alone: before any decision, no API is in it
    [Fact]
    public async Task Without_signing_in_the_index_lists_no_API_before_one_is_made_public()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();

        var (status, mediaType, index) = await Read(client, "/llms.txt", groups: null);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("text/plain", mediaType);
        Assert.Empty(Entry().Matches(index));
    }

    // #810 AC-02, AC-04: once acme-payments is made public, an agent not signed in finds it in the index and reads its
    // Markdown at once, without its owner nor its traffic; an internal API answers as an API that does not exist
    [Fact]
    public async Task Without_signing_in_a_public_API_is_listed_and_read_at_once_and_an_internal_one_answers_as_a_missing_one()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        await SpaceAdministrators.NameAsync(client, "payments-team");
        using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/acme-payments/visibility", "payments-team,foundry-admins");
        choice.Content = System.Net.Http.Json.JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "public" });
        using var chosen = await client.SendAsync(choice, TestContext.Current.CancellationToken);

        var (_, _, index) = await Read(client, "/llms.txt", groups: null);
        var (status, mediaType, markdown) = await Read(client, "/api/portal/apis/acme-payments/context.md", groups: null);
        var (internalStatus, _, internalAnswer) = await Read(client, "/api/portal/apis/acme-api-02/context.md", groups: null);
        var (missingStatus, _, missingAnswer) = await Read(client, "/api/portal/apis/acme-api-99/context.md", groups: null);

        Assert.Equal(HttpStatusCode.OK, chosen.StatusCode);
        Assert.Equal("acme-payments", Assert.Single(Entry().Matches(index)).Groups["name"].Value);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("text/markdown", mediaType);
        Assert.Contains("refunds.create", markdown, StringComparison.Ordinal);
        // Without the text of the contract that names the team; the others are read.
        Assert.Contains("Lit un remboursement.", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("payments-team", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("1284", markdown, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, internalStatus);
        Assert.Equal(missingStatus, internalStatus);
        Assert.Equal(missingAnswer.Replace("acme-api-99", "acme-api-02", StringComparison.Ordinal), internalAnswer);
    }

    // #810 AC-03: only an administrator of the owner team makes it public; the public view is unchanged
    [Fact]
    public async Task A_member_of_the_owner_team_who_does_not_administer_the_instance_cannot_make_it_public()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        await SpaceAdministrators.NameAsync(client, "payments-team");
        using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/acme-payments/visibility", "payments-team");
        choice.Content = System.Net.Http.Json.JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "public" });
        using var refused = await client.SendAsync(choice, TestContext.Current.CancellationToken);

        var (_, _, index) = await Read(client, "/llms.txt", groups: null);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Empty(Entry().Matches(index));
    }

    // #876 AC-02: a contributor of the owner team reads the visibility and is told the right they miss to change it
    [Fact]
    public async Task A_contributor_of_the_owner_team_reads_the_visibility_and_is_refused_naming_the_right_they_miss()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/acme-payments/visibility", "payments-team");
        choice.Content = System.Net.Http.Json.JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "private" });
        using var refused = await client.SendAsync(choice, TestContext.Current.CancellationToken);
        var refusal = await ContractApiTest.Body(refused);
        using var asked = ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/acme-payments/visibility", "payments-team");
        using var read = await client.SendAsync(asked, TestContext.Current.CancellationToken);
        var visibility = await ContractApiTest.Body(read);

        Assert.Equal((HttpStatusCode.Forbidden, "ApiManagementMissing"), (refused.StatusCode, refusal.GetProperty("reason").GetString()));
        Assert.Contains("API: Manage", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal(("internal", "payments-team"), (visibility.GetProperty("visibility").GetString(), visibility.GetProperty("missingRightIn").GetString()));
    }

    // #877 AC-01, AC-02, AC-03: « API: Manage » given on acme-payments alone lets a group that only reads the space choose who
    // reads this API and no other one; Foundry says who gave the right
    [Fact]
    public async Task A_right_given_on_one_API_lets_a_reader_manage_this_API_and_is_explained()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        const string Rights = "/api/admin/team-spaces/payments-team/api-rights";
        using var reader = ContractApiTest.Request(HttpMethod.Put, "/api/admin/team-spaces/payments-team/roles", "foundry-admins");
        reader.Content = System.Net.Http.Json.JsonContent.Create(new Dictionary<string, string> { ["kind"] = "group", ["name"] = "GRP-SEC-AUDIT", ["role"] = "reader" });
        using var named = await client.SendAsync(reader, TestContext.Current.CancellationToken);
        using var decision = ContractApiTest.Request(HttpMethod.Put, Rights, "foundry-admins");
        decision.Content = System.Net.Http.Json.JsonContent.Create(
            new Dictionary<string, string> { ["kind"] = "group", ["name"] = "GRP-SEC-AUDIT", ["api"] = "acme-payments", ["right"] = "manage" });
        using var given = await client.SendAsync(decision, TestContext.Current.CancellationToken);
        var rights = await ContractApiTest.Body(given);
        using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/acme-payments/visibility", "GRP-SEC-AUDIT");
        choice.Content = System.Net.Http.Json.JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "private" });
        using var chosen = await client.SendAsync(choice, TestContext.Current.CancellationToken);
        using var asked = ContractApiTest.Request(HttpMethod.Get, Rights + "/explained?api=acme-payments", "foundry-admins,payments-team");
        using var answered = await client.SendAsync(asked, TestContext.Current.CancellationToken);
        var explained = (await ContractApiTest.Body(answered)).GetProperty("rights").EnumerateArray().Last();

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK), (named.StatusCode, given.StatusCode, chosen.StatusCode, answered.StatusCode));
        Assert.Contains("acme-payments", rights.GetProperty("apis").EnumerateArray().Select(api => api.GetString()));
        Assert.Equal("manage", Assert.Single(rights.GetProperty("given").EnumerateArray()).GetProperty("right").GetString());
        Assert.Equal(("GRP-SEC-AUDIT", "reader", "manage"),
            (explained.GetProperty("name").GetString(), explained.GetProperty("role").GetString(), explained.GetProperty("right").GetString()));
        Assert.NotEmpty(explained.GetProperty("given").GetProperty("person").GetString()!);
    }

    // #588: the recette address is on the page of the API, for a person of the company alone: no other answer of the instance holds it,
    // signed in or not, not even once the API is public
    [Fact]
    public async Task The_recette_address_its_owner_team_declares_is_read_signed_in_on_the_page_of_the_API_and_nowhere_else()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        await SpaceAdministrators.NameAsync(client, "payments-team");
        const string page = "/api/portal/apis/acme-payments/recette";
        async Task<(HttpStatusCode, string)> Decide(HttpMethod method, string groups, object? body)
        {
            using var request = ContractApiTest.Request(method, page, groups);
            request.Headers.Add("Accept-Language", "en");
            request.Content = body is null ? null : System.Net.Http.Json.JsonContent.Create(body);
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            return (response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        var (declared, answer) = await Decide(HttpMethod.Put, "payments-team", new Dictionary<string, string> { ["address"] = "https://sentinelle.example/v2" });
        var (refused, _) = await Decide(HttpMethod.Put, "team-1", new Dictionary<string, string> { ["address"] = "https://pirate.example" });
        var (unread, said) = await Decide(HttpMethod.Put, "payments-team", new Dictionary<string, string> { ["address"] = "https://ines:motdepasse@sentinelle.example" });
        var (malformed, _) = await Decide(HttpMethod.Put, "payments-team", new Dictionary<string, string>());
        using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/acme-payments/visibility", "payments-team,foundry-admins");
        choice.Content = System.Net.Http.Json.JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "public" });
        using var chosen = await client.SendAsync(choice, TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.UnprocessableEntity, HttpStatusCode.BadRequest, HttpStatusCode.OK), (declared, refused, unread, malformed, chosen.StatusCode));
        Assert.Contains("\"address\":\"https://sentinelle.example/v2\",\"team\":\"payments-team\"", answer, StringComparison.Ordinal);
        Assert.DoesNotContain("motdepasse", said, StringComparison.Ordinal);
        Assert.Contains("\"address\":\"https://sentinelle.example/v2\",\"team\":null", (await Read(client, page)).Text, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Read(client, page, groups: null)).Status);
        string[] others =
        [
            "/api/portal/catalogue?scope=all", "/api/portal/search?q=sentinelle", "/api/portal/apis/acme-payments/operations", "/api/portal/apis/acme-payments/operations/refunds.get",
            "/api/portal/apis/acme-payments/context.md", "/api/portal/apis/acme-payments/operations/refunds.get/context.md", "/api/portal/apis/acme-payments/changes.md",
            "/api/portal/apis/acme-payments/visibility", "/api/public/catalogue", "/api/public/apis/acme-payments", "/llms.txt",
        ];
        foreach (var other in others)
        {
            Assert.DoesNotContain("sentinelle", (await Read(client, other, groups: "payments-team")).Text, StringComparison.Ordinal);
            Assert.DoesNotContain("sentinelle", (await Read(client, other, groups: null)).Text, StringComparison.Ordinal);
        }

        var (_, _, journal) = await Read(client, "/api/partner-decisions", "payments-team");
        Assert.Contains("\"recettes\":[{\"api\":\"acme-payments\"", journal, StringComparison.Ordinal);
        Assert.DoesNotContain("sentinelle", journal, StringComparison.Ordinal);

        var (withdrawn, none) = await Decide(HttpMethod.Delete, "payments-team", null);
        Assert.Equal(HttpStatusCode.OK, withdrawn);
        Assert.StartsWith("{\"address\":null", none, StringComparison.Ordinal);
    }

    // #588, « API: Manage » (A2.2): the use case decides from the team that owns the API, whatever team space the person works in: an
    // administrator of the owner team declares while working in a space they only read; a contributor and a reader of the owner team read
    // the address and are told the right they miss; the administrator of the instance alone is answered as anyone outside the owner team
    [Fact]
    public async Task Only_who_manages_the_API_for_its_owner_team_declares_or_withdraws_its_recette_address()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        const string page = "/api/portal/apis/acme-payments/recette";
        const string leads = "acme/payments-leads";
        const string auditors = "acme/auditors";
        var declaration = new Dictionary<string, string> { ["address"] = "https://recette.acme-payments.example/v2" };
        async Task<(HttpStatusCode Status, System.Text.Json.JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null, string? space = null)
        {
            using var request = Proposals.Request(method, route, groups, body);
            if (space is not null)
            {
                request.Headers.Add("Foundry-Team-Space", space);
            }

            return await Proposals.SendAsync(client, request);
        }

        await Send(HttpMethod.Post, "/api/admin/team-spaces", "foundry-admins", new { space = "team-1", name = "Team 1" });
        foreach (var (space, name, role) in new[] { ("payments-team", leads, "administrator"), ("team-1", leads, "reader"), ("payments-team", auditors, "reader") })
        {
            var (given, _) = await Send(HttpMethod.Put, $"/api/admin/team-spaces/{space}/roles", "foundry-admins", new { kind = "group", name, role });
            Assert.Equal(HttpStatusCode.OK, given);
        }

        var (declared, _) = await Send(HttpMethod.Put, page, leads, declaration, space: "team-1");
        Assert.Equal(HttpStatusCode.OK, declared);

        foreach (var (groups, space, reason, missing) in new[]
        {
            ("payments-team", "payments-team", "ApiManagementMissing", "payments-team"),
            (auditors, "payments-team", "ApiManagementMissing", "payments-team"),
            ("foundry-admins", null, "RecetteReservedToOwnerTeam", (string?)null),
        })
        {
            var (changed, change) = await Send(HttpMethod.Put, page, groups, new Dictionary<string, string> { ["address"] = "https://pirate.example" }, space);
            var (withdrawn, withdrawal) = await Send(HttpMethod.Delete, page, groups, space: space);
            var (read, recette) = await Send(HttpMethod.Get, page, groups);

            Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.OK), (changed, withdrawn, read));
            Assert.Equal((reason, reason), (Proposals.Refusal(change), Proposals.Refusal(withdrawal)));
            Assert.Equal((declaration["address"], null, missing), (recette.GetProperty("address").GetString(), recette.GetProperty("team").GetString(), recette.GetProperty("missingRightIn").GetString()));
            Assert.Equal(1, recette.GetProperty("decisions").GetArrayLength());
        }
    }

    // #810 AC-03: once acme-payments is private to payments-team, a person of another team finds it nowhere: its page answers
    // as an API that does not exist, and neither the catalogue, nor the search, nor /llms.txt names it; its owner team reads it
    [Fact]
    public async Task A_private_API_is_hidden_from_the_other_teams_and_read_by_its_owner_team()
    {
        using var host = new IndexHost();
        await host.SeedAsync(TestContext.Current.CancellationToken);
        using var client = host.CreateClient();
        await SpaceAdministrators.NameAsync(client, "payments-team");
        using var choice = ContractApiTest.Request(HttpMethod.Put, "/api/portal/apis/acme-payments/visibility", "payments-team");
        choice.Content = System.Net.Http.Json.JsonContent.Create(new Dictionary<string, string> { ["visibility"] = "private" });
        using var chosen = await client.SendAsync(choice, TestContext.Current.CancellationToken);

        var (privateStatus, _, privateAnswer) = await Read(client, "/api/portal/apis/acme-payments/operations");
        var (missingStatus, _, missingAnswer) = await Read(client, "/api/portal/apis/acme-api-99/operations");
        var (_, _, index) = await Read(client, "/llms.txt");
        var (_, _, catalogue) = await Read(client, "/api/portal/catalogue?scope=all");
        var (_, _, found) = await Read(client, "/api/portal/search?q=acme-payments");
        var (ownerStatus, _, _) = await Read(client, "/api/portal/apis/acme-payments/operations", "payments-team");

        Assert.Equal(HttpStatusCode.OK, chosen.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, privateStatus);
        Assert.Equal(missingStatus, privateStatus);
        Assert.Equal(missingAnswer.Replace("acme-api-99", "acme-payments", StringComparison.Ordinal), privateAnswer);
        Assert.NotEmpty(Entry().Matches(index));
        Assert.DoesNotContain("acme-payments", index, StringComparison.Ordinal);
        Assert.Contains("acme-api-02", catalogue, StringComparison.Ordinal);
        Assert.DoesNotContain("acme-payments", catalogue, StringComparison.Ordinal);
        Assert.DoesNotContain("acme-payments", found, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, ownerStatus);
    }

    private static async Task<(HttpStatusCode Status, string? MediaType, string Text)> Read(HttpClient client, string address, string? groups = Karim)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, groups);
        request.Headers.Add("Accept-Language", "fr");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        // One address, and what it says depends on who reads it: no cache keeps it, signed in or not.
        Assert.True(response.Content.Headers.ContentType?.MediaType is not ("text/plain" or "text/markdown") || response.Headers.CacheControl?.NoStore == true, address);
        return (response.StatusCode, response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [GeneratedRegex(@"^- \[(?<name>[^\]]+)\]\((?<address>[^)]+)\)", RegexOptions.Multiline)]
    private static partial Regex Entry();

    /// <summary>The host whose shared directory holds the documents of the last pass, Microcks at an address where nothing answers.</summary>
    private sealed class IndexHost : FoundryHost
    {
        private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-catalogue-index-");

        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            var payments = new CatalogueEntry(new ServedApi(Payments, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(LastPass.AddDays(-8))))
                .AuditedAs(CatalogueAudit.Succeeded(new AuditedPrint("sha256:acme-payments"), new FindingCounts(0, 2), LastPass));
            var others = Enumerable.Range(2, 39).Select(rank => new CatalogueEntry(
                new ServedApi(ApiIdentity.Of($"acme-api-{rank:00}", "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId($"team-{rank % 5}")]), new ImportDate(LastPass))));
            CatalogueEntry[] orphans = [Unowned("orphan-events", ApiProtocol.Events), Unowned("orphan-rest", ApiProtocol.Rest), Unowned("orphan-graph", ApiProtocol.GraphQl), Unowned("orphan-grpc", ApiProtocol.Grpc)];
            await new FileCatalogueStore(decisions.FullName).WriteAsync(
                InternalCatalogue.Of(CatalogueEntries.Of([payments, .. others, .. orphans], []), new CataloguePass(LastPass, VersionComparisons.None)), cancellationToken);
            var described = new CatalogueOperationDescription(
            [
                new CatalogueOperation("POST /refunds", "refunds.create", "remboursements", [Field("amount")]) { Description = "Demandez à payments-team." },
                new CatalogueOperation("GET /refunds/{refundId}", "refunds.get", "remboursements", [Field("refundId")]) { Description = "Lit un remboursement." },
            ]);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(Payments, described,
                new OperationsTraffic(LastPass, [new OperationTraffic("POST /refunds", 1284, [new FieldTraffic("amount", 1284)])]), [], cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(orphans[0].Api.Identity,
                new CatalogueOperationDescription([new CatalogueOperation("SUBSCRIBE orders/created", null, null, [])])
                {
                    Channels = new CatalogueChannels(true, [new CatalogueChannel("SUBSCRIBE orders/created", "sends", "orders/created", [], [])], []),
                },
                new OperationsTraffic(LastPass, []), [], cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(orphans[2].Api.Identity,
                new CatalogueOperationDescription([new CatalogueOperation("QUERY film", null, null, [])])
                {
                    GraphQl = new CatalogueGraphQl(true, [new CatalogueGraphQlRoot("QUERY", "Query")], [new CatalogueGraphQlType("Query", "object") { Fields = [new CatalogueGraphQlField("film", "String")] }]),
                },
                new OperationsTraffic(LastPass, []), [], cancellationToken);
            await new FileApiOperationsStore(decisions.FullName).WriteAsync(orphans[3].Api.Identity,
                new CatalogueOperationDescription([new CatalogueOperation("CreateRefund", null, null, [])])
                {
                    Grpc = new CatalogueGrpc(true, [new CatalogueGrpcMethod("CreateRefund", ".Asked", ".Asked")], [new CatalogueGrpcMessage(".Asked", [new CatalogueGrpcField("amount", 1, "string", "singular")])], []),
                },
                new OperationsTraffic(LastPass, []), [], cancellationToken);
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions.FullName,
            ["foundry.microcks.url"] = NothingListening(),
            ["foundry.microcks.timeout"] = "1s",
        };

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && Directory.Exists(decisions.FullName))
            {
                decisions.Delete(recursive: true);
            }
        }

        private static CatalogueEntry Unowned(string name, ApiProtocol protocol) =>
            new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), protocol), new ApiImport(ApiOwner.Common(), new ImportDate(LastPass)));

        private static CatalogueField Field(string name) =>
            new(name, "body", new CatalogueFieldType("string", null, null, null), true, new CatalogueFieldRules([], null, null, null, null, null, null, null));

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
