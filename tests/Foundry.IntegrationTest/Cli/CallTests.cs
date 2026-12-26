using System.Net.Http.Json;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry call &lt;api&gt; &lt;operation&gt; …</c> (FR-501, FR-502): the command line asks a Foundry host started on a
/// real port, signed in as checkout-team, for the operation its catalogue serves, and sends the request to the mock of the
/// API in the shared Microcks; its answer comes as a line, or as a JSON document with <c>--json</c> (FR-503). acme-payments 2.3.0 of payments-team and acme-loyalty 1.0.0 of loyalty-team
/// (tests/Resources/reference/foundry-call) are imported there, each from the repository bound to its team.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class CallTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves.</summary>
    private const string GitHub = "http://github.invalid";

    private static readonly string[] Refund = RefundOf("2500");

    private static string[] RefundOf(string amount) => ["pay_31Fz9c", "--amount", amount, "--currency", "EUR", "--reason", "CUSTOMER_REQUEST"];

    // Walking skeleton of S1_Karim crée un remboursement sur le mock d'acme-payments sans donner de cible (AC-01)
    [Fact]
    public async Task Karim_creates_a_refund_on_the_mock_of_acme_payments_without_naming_a_target()
    {
        using var host = await StartedAsync(owned: true);

        var run = await CliRun.In(Variables(host), ["call", "acme-payments", "refunds.create", .. Refund]);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(("201 · refundId rf_7Hk2Qa · status ACCEPTED (mock)\n", string.Empty), (run.Output, run.Errors));
    }

    // AC-02: the same command line calls the API of another team, by the operation name client generate --ops takes.
    [Fact]
    public async Task Karim_reads_the_points_of_a_customer_on_the_mock_of_acme_loyalty()
    {
        using var host = await StartedAsync(owned: true);

        var run = await CliRun.In(Variables(host), "call", "acme-loyalty", "points.get", "cus_8Lq2");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal(("200 · customerId cus_8Lq2 · points 1250 (mock)\n", string.Empty), (run.Output, run.Errors));
    }

    // AC-03: an operation the contract does not name is unknown, in the language of the person.
    [Theory]
    [InlineData("en_US.UTF-8", "refunds.archive", "unknown operation refunds.archive: the contract in force of acme-payments does not name it\n")]
    [InlineData("fr_FR.UTF-8", "refunds.archive", "opération inconnue refunds.archive : le contrat en vigueur de l'API acme-payments ne la nomme pas\n")]
    public async Task An_operation_the_contract_does_not_name_is_refused_and_no_answer_is_shown(string locale, string operation, string refusal)
    {
        using var host = await StartedAsync(owned: true);

        var run = await CliRun.In(new Dictionary<string, string>(Variables(host)) { ["LANG"] = locale }, "call", "acme-payments", operation, "pay_31Fz9c");

        Assert.Equal((1, string.Empty, refusal), (run.ExitCode, run.Output, run.Errors));
    }

    // FR-503, AC-02: one document, the same keys at each call, the answer of the API as it is.
    [Fact]
    public async Task With_json_the_agent_of_Karim_reads_the_refund_in_one_stable_document()
    {
        using var host = await StartedAsync(owned: true);

        var first = await CliRun.In(Variables(host), ["call", "acme-payments", "refunds.create", .. Refund, "--json"]);
        var second = await CliRun.In(Variables(host), ["call", "acme-payments", "refunds.create", "--json", .. Refund]);

        Assert.True(first.ExitCode == 0, first.Described);
        Assert.Equal(string.Empty, first.Errors);
        using var document = JsonDocument.Parse(first.Output);
        var root = document.RootElement;
        Assert.Equal((1, "success", 201, "mock"), (root.GetProperty("schemaVersion").GetInt32(), root.GetProperty("outcome").GetString(), root.GetProperty("status").GetInt32(), root.GetProperty("target").GetString()));
        Assert.Equal(("rf_7Hk2Qa", "ACCEPTED"), (root.GetProperty("body").GetProperty("refundId").GetString(), root.GetProperty("body").GetProperty("status").GetString()));
        Assert.Equal(first.Output, second.Output);
    }

    // FR-503, AC-03 and AC-04: the error the contract declares and the answer it does not, in both forms, by two exit codes.
    [Theory]
    [InlineData("90000", 2, "422 AMOUNT_EXCEEDS_PAYMENT · le montant dépasse le reste à rembourser (mock)\n",
        """{"schemaVersion":1,"outcome":"declared-error","api":"acme-payments","operation":"refunds.create","target":"mock","status":422,"error":{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant dépasse le reste à rembourser"},"refusal":null,"mediaType":"application/json","body":{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant dépasse le reste à rembourser"},"text":null,"notices":null}""")]
    [InlineData("1200", 3, "réponse non déclarée par le contrat · 500 · trace 7f3a (mock)\n",
        """{"schemaVersion":1,"outcome":"undeclared-response","api":"acme-payments","operation":"refunds.create","target":"mock","status":500,"error":null,"refusal":null,"mediaType":"application/json","body":{"trace":"7f3a"},"text":null,"notices":null}""")]
    public async Task An_error_the_contract_declares_and_an_answer_it_does_not_have_their_own_exit_code(string amount, int code, string line, string expected)
    {
        using var host = await StartedAsync(owned: true);
        var french = new Dictionary<string, string>(Variables(host)) { ["LANG"] = "fr_FR.UTF-8" };

        var shown = await CliRun.In(french, ["call", "acme-payments", "refunds.create", .. RefundOf(amount)]);
        var json = await CliRun.In(french, ["call", "acme-payments", "refunds.create", .. RefundOf(amount), "--json"]);

        Assert.Equal((code, line, string.Empty), (shown.ExitCode, shown.Output, shown.Errors));
        Assert.Equal((code, string.Empty), (json.ExitCode, json.Errors));
        using var document = JsonDocument.Parse(json.Output);
        using var written = JsonDocument.Parse(expected);
        Assert.True(JsonElement.DeepEquals(written.RootElement, document.RootElement), json.Output);
    }

    // Q4: an API the catalogue does not serve to Karim is one that does not exist; an API no team owns is not called.
    [Fact]
    public async Task An_API_no_team_owns_is_not_called_and_one_the_catalogue_does_not_serve_does_not_exist()
    {
        using var host = await StartedAsync(owned: false);

        var common = await CliRun.In(Variables(host), ["call", "acme-payments", "refunds.create", .. Refund]);
        var absent = await CliRun.In(Variables(host), ["call", "acme-inexistante", "refunds.create", .. Refund]);

        Assert.Equal((1, string.Empty, "acme-payments has no owner\n"), (common.ExitCode, common.Output, common.Errors));
        Assert.Equal((1, string.Empty, "unknown API: foundry apis lists those you may see\n"), (absent.ExitCode, absent.Output, absent.Errors));

        // A4.2: nor is its contract read by its direct address, that Microcks would give.
        using var client = new HttpClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, host.Address + "api/microcks/apis/acme-payments/2.3.0", "checkout-team");
        using var contract = await client.SendAsync(request, TestContext.Current.CancellationToken);
        await contract.AssertRefusedAsync(System.Net.HttpStatusCode.Forbidden, "ApiWithoutOwner");
    }

    // FR-502, AC-01 of the recette: Inès declares the address on the real host, Karim calls it with his secret, sent as the contract asks.
    [Fact]
    public async Task Karim_reads_a_refund_on_the_recette_Ines_declared_in_the_catalogue()
    {
        await using var recette = await RecetteServer.Answering(context =>
        {
            context.Response.StatusCode = context.Request.Method == "POST" ? 201 : 200;
            return context.Response.WriteAsJsonAsync(new { refundId = "rf_7Hk2Qa", status = "ACCEPTED" });
        });
        using var host = await StartedAsync(owned: true);
        var variables = new Dictionary<string, string>(Variables(host)) { ["FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS"] = "rct_9Xp2Lm7Q", ["SSL_CERT_FILE"] = recette.CertificateFile };
        string[] call = ["call", "acme-payments", "refunds.get", "rf_7Hk2Qa", "--target", "recette"];

        var before = await CliProcess.In(variables, call);
        using var client = new HttpClient();
        await SpaceAdministrators.NameAsync(client, "payments-team", host.Address);
        using var declaration = ContractApiTest.Request(HttpMethod.Put, host.Address + "api/portal/apis/acme-payments/recette", "payments-team");
        declaration.Content = JsonContent.Create(new Dictionary<string, string> { ["address"] = recette.Address });
        using var declared = await client.SendAsync(declaration, TestContext.Current.CancellationToken);
        var after = await CliProcess.In(variables, call);

        Assert.Equal((3, "the team that owns acme-payments has declared no recette for it: ask them to declare its address on the page of the API\n"), (before.ExitCode, before.Errors));
        Assert.Equal(System.Net.HttpStatusCode.OK, declared.StatusCode);
        Assert.Equal((0, "200 · refundId rf_7Hk2Qa · status ACCEPTED (recette)\n", string.Empty), (after.ExitCode, after.Output, after.Errors));
        Assert.Equal("Bearer rct_9Xp2Lm7Q", Assert.Single(recette.Requests).Headers["Authorization"]);

        // FR-506: with the contract of the catalogue, a refund is refused until --allow-write, then sent once.
        string[] create = ["call", "acme-payments", "refunds.create", .. Refund, "--target", "recette"];
        var refused = await CliProcess.In(variables, create);
        Assert.Equal((1, "Writing disabled outside the mock: add --allow-write to write on the recette\n"), (refused.ExitCode, refused.Errors));
        Assert.Single(recette.Requests);
        var allowed = await CliProcess.In(variables, [.. create, "--allow-write"]);
        Assert.Equal((0, "201 · refundId rf_7Hk2Qa · status ACCEPTED (recette)\n", string.Empty), (allowed.ExitCode, allowed.Output, allowed.Errors));
        Assert.Equal(("POST /v2/payments/pay_31Fz9c/refunds", """{"amount":2500,"currency":"EUR","reason":"CUSTOMER_REQUEST"}"""), (recette.Requests[^1].Line, recette.Requests[^1].Body));
        Assert.Equal(2, recette.Requests.Count);
    }

    private static Dictionary<string, string> Variables(CallHost host) => new() { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = host.Address };

    private async Task<CallHost> StartedAsync(bool owned)
    {
        var token = TestContext.Current.CancellationToken;
        var importers = new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint());
        foreach (var (api, version, repository) in new[] { ("acme-payments", "2.3.0", "payments"), ("acme-loyalty", "1.0.0", "loyalty") })
        {
            infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/foundry-call/" + api + "-" + version + ".yaml"), api + "-" + version + ".yaml");
            await importers.DeclareAsync(GitHub + "/repos/acme/" + repository + "-contracts/contents/" + api + ".yaml", api, version, cancellation: token);
        }

        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/foundry-call/acme-payments-2.3.0-examples.yaml"));
        var host = new CallHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), owned);
        host.UseKestrel(0);
        host.StartServer();
        await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);
        await host.Services.GetRequiredService<ProjectApiOperationsUseCase>().HandleAsync(new ProjectApiOperationsCommand(PassId.New()), token);
        return host;
    }

    /// <summary>The host Karim's command line asks, signed in as checkout-team, the repositories bound to their teams when the APIs are owned.</summary>
    private sealed class CallHost(string microcks, bool owned) : FoundryHost
    {
        /// <summary>The address of the port the system gave the host: a port chosen beforehand may be taken by the time the host starts.</summary>
        public string Address => ClientOptions.BaseAddress.ToString();

        protected override string? Groups => "checkout-team";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github.url"] = GitHub,
            ["foundry.github.team-bindings"] = owned ? "payments-team=acme/payments-contracts,loyalty-team=acme/loyalty-contracts" : "payments-team=acme/other",
            ["foundry.catalogue.projection-interval"] = "PT0S",
        };
    }
}
