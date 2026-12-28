using System.Text.Json;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Decides for the edges of <c>foundry apis</c> and of <c>foundry call &lt;api&gt;</c> the catalogue of
/// <see cref="DiscoveryTests"/> does not have: the exit codes, the two JSON documents and their published schemas, an instance
/// that gives no list or an older one, an owner Foundry cannot tell, an operation no call takes, what a terminal is never sent.
/// The instance is a server of the test's process.
/// </summary>
public sealed class DiscoveryCommandLineTests
{
    private const string Token = "jeton-de-karim";

    private const string Catalogue = """
        {"verifiedAt":"2026-12-09T10:40:00Z","apis":[
        {"name":"legacy-orders","version":"0.9.0","protocol":"REST","owner":{"kind":"unknown","teams":[]},"importedAt":null,"divergences":{"breaking":4,"nonBreaking":0,"accepted":0,"checkedAt":"2026-12-09T10:20:00Z"}},
        {"name":"orders-events","version":"1.0.0","protocol":"EVENT","owner":{"kind":"team","teams":["checkout-team","orders-team"]},"importedAt":"2026-12-01T09:00:00Z","divergences":{"breaking":2,"nonBreaking":3,"accepted":1,"checkedAt":"2026-12-09T10:20:00+02:00"}},
        {"name":"\u001b[31mred\u009b","version":"1\n2","protocol":"REST","owner":{"kind":"team","teams":["checkout-team"]},"importedAt":null,"divergences":{"breaking":null,"nonBreaking":null,"accepted":null,"checkedAt":null}}]}
        """;

    private const string Lines =
        "legacy-orders v0.9.0 · REST · owner unknown\n"
        + "orders-events v1.0.0 · EVENT · checkout-team, orders-team · 5 contract / traffic divergences of which 2 breaking, 1 accepted · seen on 2026-12-09 at 08:20 UTC\n"
        + "\\u001B[31mred\\u009B v1\\u000A2 · REST · checkout-team · no traffic observed\n"
        + "3 APIs · catalogue read on 2026-12-09 at 10:40 UTC\n";

    private const string Scores = """
        {"scores":[
        {"api":"legacy-orders","agents":{"percent":90,"status":"agent-ready","keptUntil":null},"humans":{"percent":90,"status":"ready","keptUntil":null}},
        {"api":"orders-events","agents":{"percent":84,"status":"machine-readable","keptUntil":null},"humans":{"percent":95,"status":"exemplary","keptUntil":null}},
        {"api":"\u001b[31mred\u009b","agents":{"percent":72,"status":"new\u001bstatus","keptUntil":"2027-01-08T10:40:00Z"},"humans":{"percent":40,"status":"basic","keptUntil":null}}]}
        """;

    private const string Operations = """
        {"name":"acme-payments","version":"2.3.0","protocol":"REST","owner":{"kind":"team","teams":["payments-team"]},"operations":[
        {"operation":"GET /health","key":"GET /health","group":null,"fields":[]},
        {"operation":"refunds.create","key":"POST /refunds/{paymentId}","group":"refunds","fields":[{"name":"paymentId","place":"path","required":true},{"name":"amount","place":"body","required":true},{"name":"X-Trace","place":"header","required":false},{"name":"dryRun","place":"query","required":false},{"name":"sid","place":"cookie","required":false}]},
        {"operation":"\u001b]0;x\u0007","key":"GET /x","group":"\u202egroup","fields":[]}]}
        """;

    // Without a scope, every API; with --json, the same list in the one document of the published schema.
    [Theory]
    [InlineData("all")]
    [InlineData("all", "--all")]
    [InlineData("mine", "--mine")]
    [InlineData("common", "--unowned")]
    [InlineData("all", "--mine=false")]
    public async Task The_list_is_the_one_the_instance_serves_in_the_scope_chosen(string asked, params string[] scope)
    {
        using var foundry = new LocalAnswers(200, Catalogue);

        var run = await CliRun.In(Variables(foundry.Address), ["apis", .. scope]);

        Assert.Equal((0, Lines, string.Empty), (run.ExitCode, run.Output, run.Errors));
        Assert.Equal(["GET /api/portal/catalogue?scope=" + asked, "GET /api/portal/scores"], foundry.Requests.Select(request => request.Line));
        Assert.All(foundry.Requests, request => Assert.Equal("Bearer " + Token, request.Headers["Authorization"]));
    }

    // #982 AC-03: the status of the contract for the agents on the line, for both in the document; a status this command does not know is written as served
    [Fact]
    public async Task Each_API_of_a_team_carries_the_status_of_its_contract()
    {
        using var foundry = new LocalAnswers(target => (200, target == "/api/portal/scores" ? Scores : Catalogue));

        var run = await CliRun.In(Variables(foundry.Address), "apis");
        var french = await CliRun.In(new Dictionary<string, string>(Variables(foundry.Address)) { ["LANG"] = "fr_FR.UTF-8" }, "apis");
        var document = await DocumentAsync("api-list", foundry.Address, 0, "apis", "--json");

        var lines = run.Output.Split('\n');
        Assert.Equal("legacy-orders v0.9.0 · REST · owner unknown", lines[0]);
        Assert.StartsWith("orders-events v1.0.0 · EVENT · checkout-team, orders-team · agents: Machine-readable, 84% · 5 contract", lines[1], StringComparison.Ordinal);
        Assert.Equal("\\u001B[31mred\\u009B v1\\u000A2 · REST · checkout-team · agents: new\\u001Bstatus, to confirm, 72% · no traffic observed", lines[2]);
        Assert.Contains(" · agents : Machine-readable, 84 % · ", french.Output, StringComparison.Ordinal);
        var apis = document.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("score")).ToList();
        Assert.Equal(JsonValueKind.Null, apis[0].ValueKind);
        Assert.Equal("""{"agents":{"percent":84,"status":"machine-readable","keptUntil":null},"humans":{"percent":95,"status":"exemplary","keptUntil":null}}""", apis[1].GetRawText());
        Assert.Equal(new DateTimeOffset(2027, 1, 8, 10, 40, 0, TimeSpan.Zero), apis[2].GetProperty("agents").GetProperty("keptUntil").GetDateTimeOffset());
    }

    // #1055 AC-02: the four statuses of the agents, by the same names in both languages
    [Theory]
    [InlineData("human-only", "Human-only")]
    [InlineData("machine-readable", "Machine-readable")]
    [InlineData("agent-ready", "Agent-ready")]
    [InlineData("agent-native", "Agent-native")]
    public async Task The_line_names_what_an_agent_can_do_with_the_API(string status, string words)
    {
        using var foundry = new LocalAnswers(target => (200, target == "/api/portal/scores" ? Scores.Replace("\"machine-readable\"", $"\"{status}\"", StringComparison.Ordinal) : Catalogue));

        var run = await CliRun.In(Variables(foundry.Address), "apis");
        var french = await CliRun.In(new Dictionary<string, string>(Variables(foundry.Address)) { ["LANG"] = "fr_FR.UTF-8" }, "apis");

        Assert.Contains($" · agents: {words}, 84% · ", run.Output, StringComparison.Ordinal);
        Assert.Contains($" · agents : {words}, 84 % · ", french.Output, StringComparison.Ordinal);
    }

    // An instance without the points, older or refusing them, still gives its list.
    [Theory]
    [InlineData(404, "")]
    [InlineData(403, """{"reason":"TokenNotAccepted","detail":"no"}""")]
    [InlineData(200, "<html>sign in</html>")]
    [InlineData(200, """{"scores":[{"agents":{"percent":84,"status":"agent-ready"}},{"api":"orders-events"},{"api":"orders-events","agents":{"percent":84,"status":"agent-ready"},"humans":{"percent":84}},{"api":"orders-events","agents":{"status":"agent-ready"},"humans":{"percent":84,"status":"ready"}}]}""")]
    public async Task Without_the_points_the_list_is_the_one_the_instance_serves(int status, string scores)
    {
        using var foundry = new LocalAnswers(target => target == "/api/portal/scores" ? (status, scores) : (200, Catalogue));

        var run = await CliRun.In(Variables(foundry.Address), "apis");

        Assert.Equal((0, Lines, string.Empty), (run.ExitCode, run.Output, run.Errors));
    }

    [Fact]
    public async Task With_json_the_list_is_one_document_and_an_API_no_team_owns_shows_no_divergence_the_instance_would_give()
    {
        using var foundry = new LocalAnswers(200, Catalogue);

        var document = await DocumentAsync("api-list", foundry.Address, 0, "apis", "--unowned", "--json");

        Assert.Equal(("listed", "unowned", "2026-12-09T10:40:00+00:00"), (Text(document, "outcome"), Text(document, "scope"), Text(document, "readAt")));
        var apis = document.GetProperty("apis").EnumerateArray().ToList();
        Assert.Equal(
            """{"name":"legacy-orders","version":"0.9.0","protocol":"REST","owner":{"kind":"unknown","teams":[]},"importedAt":null,"divergences":null,"score":null}""",
            apis[0].GetRawText());
        Assert.Equal(
            """{"name":"orders-events","version":"1.0.0","protocol":"EVENT","owner":{"kind":"team","teams":["checkout-team","orders-team"]},"importedAt":"2026-12-01T09:00:00+00:00","divergences":{"breaking":2,"nonBreaking":3,"accepted":1,"checkedAt":"2026-12-09T10:20:00+02:00"},"score":null}""",
            apis[1].GetRawText().Replace("\\u002B", "+", StringComparison.Ordinal));
        Assert.Equal("\u001b[31mred\u009b", Text(apis[2], "name"));
    }

    [Theory]
    [InlineData("""{"verifiedAt":"2026-12-09T10:40:00Z","apis":[]}""", "no API in this scope · catalogue read on 2026-12-09 at 10:40 UTC\n")]
    [InlineData("""{"verifiedAt":null,"apis":[]}""", "no API in this scope · catalogue not read yet\n")]
    public async Task An_empty_list_is_a_list(string catalogue, string line)
    {
        using var foundry = new LocalAnswers(200, catalogue);

        var run = await CliRun.In(Variables(foundry.Address), "apis", "--mine");
        var document = await DocumentAsync("api-list", foundry.Address, 0, "apis", "--mine", "--json");

        Assert.Equal((0, line, string.Empty), (run.ExitCode, run.Output, run.Errors));
        Assert.Equal(0, document.GetProperty("apis").GetArrayLength());
    }

    // 64 for a command it does not accept, 1 when the instance gives no list; as a line or in the document.
    [Theory]
    [InlineData(64, "usage.apis-scope", "choose one of --mine, --unowned and --all", null, 200, "--mine", "--all")]
    [InlineData(64, "usage.foundry-url-insecure", "--foundry-url needs https", "all", 200, "--foundry-url", "http://foundry.example.com")]
    [InlineData(1, "NotSignedIn", "sign in", "mine", 401, "--mine")]
    [InlineData(1, "NotSignedIn", "sign in", "all", 500)]
    public async Task What_stops_the_list_is_told_with_its_exit_code(int code, string reason, string message, string? scope, int status, params string[] typed)
    {
        using var foundry = new LocalAnswers(status, """{"reason":"NotSignedIn","detail":"sign in"}""");

        var run = await CliRun.In(Variables(foundry.Address), ["apis", .. typed]);
        var document = await DocumentAsync("api-list", foundry.Address, code, ["apis", .. typed, "--json"]);

        Assert.Equal((code, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith(message, run.Errors, StringComparison.Ordinal);
        Assert.Equal((code == 64 ? "usage-error" : "unavailable", scope, reason), (Text(document, "outcome"), Text(document, "scope"), Text(document.GetProperty("refusal"), "reason")));
        Assert.Equal(JsonValueKind.Null, document.GetProperty("apis").ValueKind);
    }

    [Fact]
    public async Task An_instance_that_does_not_answer_stops_each_list_with_the_code_of_its_command()
    {
        var nowhere = "http://127.0.0.1:" + ClientGenerateTests.FreePort();

        var apis = await DocumentAsync("api-list", nowhere, 1, "apis", "--json");
        var operations = await DocumentAsync("operation-list", nowhere, 3, "call", "acme-payments", "--json");

        Assert.All([apis, operations], document => Assert.Equal(("unavailable", "FoundryUnreachable"), (Text(document, "outcome"), Text(document.GetProperty("refusal"), "reason"))));
    }

    [Theory]
    [InlineData("Unmatched argument at index 1: 'acme-payments'", "apis", "acme-payments")]
    [InlineData("Unknown option: '--common'", "apis", "--common")]
    public async Task Foundry_apis_takes_nothing_else(string refusal, params string[] typed)
    {
        var run = await CliRun.Of(typed);

        Assert.Equal((64, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith(refusal + "\nUsage: foundry apis ", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_operations_are_listed_by_group_and_the_one_without_operationId_says_no_call_takes_it()
    {
        using var foundry = new LocalAnswers(200, Operations);

        var run = await CliRun.In(Variables(foundry.Address), "call", "acme-payments");

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Errors));
        Assert.Equal(
            "acme-payments v2.3.0 · 3 operations\n"
            + "no group\n"
            + "  GET /health · without operationId, foundry call does not take it\n"
            + "refunds\n"
            + "  refunds.create (paymentId, amount, [X-Trace], [dryRun])\n"
            + "\\u202Egroup\n"
            + "  \\u001B]0;x\\u0007\n",
            run.Output);
        Assert.Equal("GET /api/portal/apis/acme-payments/operations", Assert.Single(foundry.Requests).Line);
    }

    [Fact]
    public async Task With_json_the_operations_are_one_document()
    {
        using var foundry = new LocalAnswers(200, Operations);

        var document = await DocumentAsync("operation-list", foundry.Address, 0, "call", "acme-payments", "--json");

        Assert.Equal(("listed", "acme-payments", "2.3.0"), (Text(document, "outcome"), Text(document, "api"), Text(document, "version")));
        var groups = document.GetProperty("groups").EnumerateArray().ToList();
        Assert.Equal("""{"group":null,"operations":[{"operation":null,"key":"GET /health","callable":false,"writeOption":null,"arguments":[]}]}""", groups[0].GetRawText());
        // FR-503, FR-506: an agent reads there which operations need the option outside the mock.
        Assert.Equal(["--allow-write", null], groups[1..].Select(group => group.GetProperty("operations")[0].GetProperty("writeOption").GetString()));
        Assert.Equal(
            """[{"name":"paymentId","place":"path","required":true},{"name":"amount","place":"body","required":true},{"name":"X-Trace","place":"header","required":false},{"name":"dryRun","place":"query","required":false}]""",
            groups[1].GetProperty("operations")[0].GetProperty("arguments").GetRawText());
    }

    // The sign-in page of a proxy or another service answers 200: neither an empty list nor an API without owner.
    [Theory]
    [InlineData("<html>sign in</html>")]
    [InlineData("""{"error":"not here"}""")]
    [InlineData("")]
    public async Task An_answer_that_is_no_catalogue_is_told_as_such(string answer)
    {
        using var other = new LocalAnswers(200, answer);

        var apis = await DocumentAsync("api-list", other.Address, 1, "apis", "--json");
        var operations = await DocumentAsync("operation-list", other.Address, 3, "call", "acme-payments", "--json");
        var call = await CliRun.In(Variables(other.Address), "call", "acme-payments", "refunds.list");

        Assert.All([apis, operations], document => Assert.Equal(("unavailable", "CatalogueAnswerUnreadable"), (Text(document, "outcome"), Text(document.GetProperty("refusal"), "reason"))));
        Assert.Equal((3, string.Empty), (call.ExitCode, call.Output));
        Assert.StartsWith("what answers at the address of Foundry is not its catalogue", call.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_operation_that_requires_a_cookie_is_said_not_callable()
    {
        using var foundry = new LocalAnswers(200, Operations.Replace("\"fields\":[]}]}", "\"fields\":[{\"name\":\"sid\",\"place\":\"cookie\",\"required\":true}]}]}", StringComparison.Ordinal));

        var run = await CliRun.In(Variables(foundry.Address), "call", "acme-payments");
        var document = await DocumentAsync("operation-list", foundry.Address, 0, "call", "acme-payments", "--json");

        Assert.EndsWith("  \\u001B]0;x\\u0007 · requires a cookie or a header foundry call never sends\n", run.Output, StringComparison.Ordinal);
        Assert.Equal([false, true, false], document.GetProperty("groups").EnumerateArray().Select(group => group.GetProperty("operations")[0].GetProperty("callable").GetBoolean()));
    }

    // The exit codes of foundry call: 1 for an API it does not call, 3 when the instance does not tell.
    [Theory]
    [InlineData(1, "ProtocolNotCallable", "acme-payments is served as EVENT: foundry call only calls REST APIs", "\"protocol\":\"REST\"", "\"protocol\":\"EVENT\"")]
    [InlineData(1, "ApiWithoutOwner", "acme-payments has no known owner: it is not called until a team owns it", "\"kind\":\"team\"", "\"kind\":\"unknown\"")]
    [InlineData(3, "OperationFieldsNotServed", "this Foundry instance is older than the command line and does not say which arguments the operations of acme-payments take. Update the instance.", ",\"fields\":[]", "")]
    [InlineData(3, "ListingFailed", "the list failed: ", "\"payments-team\"", "\"Not A Team\"")]
    public async Task An_API_whose_operations_no_call_takes_is_refused(int code, string reason, string message, string served, string other)
    {
        using var foundry = new LocalAnswers(200, Operations.Replace(served, other, StringComparison.Ordinal));

        var run = await CliRun.In(Variables(foundry.Address), "call", "acme-payments");
        var document = await DocumentAsync("operation-list", foundry.Address, code, "call", "acme-payments", "--json");

        Assert.Equal((code, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith(message, run.Errors, StringComparison.Ordinal);
        Assert.Equal((code == 1 ? "usage-error" : "unavailable", reason), (Text(document, "outcome"), Text(document.GetProperty("refusal"), "reason")));
        Assert.Equal((JsonValueKind.Null, JsonValueKind.Null), (document.GetProperty("version").ValueKind, document.GetProperty("groups").ValueKind));
    }

    // 0 says that the operations were listed: the version is not answered in their place.
    [Fact]
    public async Task The_version_asked_after_the_API_is_refused()
    {
        var run = await CliRun.Of("call", "acme-payments", "--version");

        Assert.Equal((1, string.Empty), (run.ExitCode, run.Output));
    }

    [Fact]
    public async Task The_help_fits_a_terminal()
    {
        var run = await CliRun.Of("apis", "--help");

        Assert.Equal(0, run.ExitCode);
        Assert.All(["--mine", "--unowned", "--all", "--json"], option => Assert.Contains(option, run.Output, StringComparison.Ordinal));
        Assert.All(run.Output.Split('\n'), line => Assert.True(line.Length <= 80, line));
    }

    /// <summary>The document the command writes, alone, with this exit code: ASCII, one the published schema describes, with every key it names.</summary>
    private static async Task<JsonElement> DocumentAsync(string schema, string address, int code, params string[] typed)
    {
        var run = await CliRun.In(Variables(address), typed);
        Assert.Equal((code, string.Empty), (run.ExitCode, run.Errors));
        return await PublishedDocument.ReadAsync(schema, run.Output);
    }

    private static string? Text(JsonElement element, string member) => element.GetProperty(member).GetString();

    private static Dictionary<string, string> Variables(string foundry) => new() { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = foundry, ["FOUNDRY_TOKEN"] = Token };
}
