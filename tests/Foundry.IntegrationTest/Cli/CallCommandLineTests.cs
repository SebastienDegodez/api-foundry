using System.Text.Json;
using Json.Schema;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Decides for the edges of <c>foundry call</c> no mock of a contract reaches: the exit codes (1 refused before anything is
/// sent, 2 an error the contract declares, 3 an answer it does not declare, or no answer), the JSON document of <c>--json</c>, what a terminal is never sent, whom the person's token goes to, and how the
/// command line reads the arguments of a contract. The instance and the mock are servers of the test's process.
/// </summary>
public sealed class CallCommandLineTests
{
    private const string Token = "jeton-de-karim";

    /// <summary>The responses <c>payments.archive</c> declares.</summary>
    private const string Responses = """["200","404","503"]""";

    private static readonly string[] Archive = ["call", "acme-payments", "payments.archive", "pay_31Fz9c"];

    [Theory]
    [InlineData(200, 0, "success", "200 · code x · at 7 (mock)")]
    [InlineData(404, 2, "declared-error", "404 x · at 7 (mock)")]
    [InlineData(503, 3, "declared-error", "503 x · at 7 (mock)")]
    [InlineData(201, 3, "undeclared-response", "response the contract does not declare · 201 · code x · at 7 (mock)")]
    [InlineData(422, 3, "undeclared-response", "response the contract does not declare · 422 · code x · at 7 (mock)")]
    [InlineData(500, 3, "undeclared-response", "response the contract does not declare · 500 · code x · at 7 (mock)")]
    public async Task The_exit_code_tells_what_the_answer_is_for_the_contract_and_the_answer_is_shown(int status, int code, string outcome, string line)
    {
        using var mock = new LocalAnswers(status, """{"code":"x","at":7}""");
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, Archive);
        var json = await JsonAsync(foundry, code, Archive);

        Assert.Equal((code, line + "\n", string.Empty), (run.ExitCode, run.Output, run.Errors));
        Assert.Equal((outcome, status, "x"), (json.GetProperty("outcome").GetString(), json.GetProperty("status").GetInt32(), json.GetProperty("body").GetProperty("code").GetString()));
    }

    // The code and the message are those of the body, or absent: no other member stands for them.
    [Theory]
    [InlineData("""{"code":"C","message":"m","left":{"code":1}}""", "404 C · m · left.code 1 (mock)", "C", "m")]
    [InlineData("""{"code":42}""", "404 42 (mock)", "42", null)]
    [InlineData("""{"message":"m","code":null}""", "404 · m · code null (mock)", null, "m")]
    [InlineData("""{"error":"e","detail":"d"}""", "404 · error e · detail d (mock)", null, null)]
    [InlineData("""{"code":"","message":["m"]}""", "404 · code  · message [1] (mock)", null, null)]
    [InlineData("""{"code":"A","code":"B","message":"m"}""", "404 B · m · code A (mock)", "B", "m")]
    [InlineData("[1]", "404 · [1] (mock)", null, null)]
    [InlineData("gone", "404 · gone (mock)", null, null)]
    [InlineData("", "404 (mock)", null, null)]
    public async Task A_declared_error_names_the_code_and_the_message_its_body_gives(string body, string line, string? code, string? message)
    {
        using var mock = new LocalAnswers(404, body);
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, Archive);
        var error = (await JsonAsync(foundry, 2, Archive)).GetProperty("error");

        Assert.Equal((2, line + "\n"), (run.ExitCode, run.Output));
        Assert.Equal((code, message), (error.GetProperty("code").GetString(), error.GetProperty("message").GetString()));
    }

    // One document in every case the command could read, with the keys of the published schema and nothing else.
    [Theory]
    [InlineData(200, """{"price":25.00,"city":"Orléans\u009b"}""", 0)]
    [InlineData(200, "<p>\u001b[31mno</p>", 0)]
    [InlineData(200, """{"at":"\ud800"}""", 0)]
    [InlineData(200, "", 0)]
    [InlineData(404, "{}", 2)]
    [InlineData(500, "{}", 3)]
    public async Task The_document_has_the_keys_of_its_published_schema_and_holds_the_answer_as_it_is(int status, string body, int code)
    {
        using var mock = new LocalAnswers(status, body);
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, [.. Archive, "--json"]);

        Assert.Equal((code, string.Empty), (run.ExitCode, run.Errors));
        await AssertPublishedAsync(run.Output);
        Assert.All(run.Output[..^1], character => Assert.InRange(character, ' ', '~'));
        using var document = JsonDocument.Parse(run.Output);
        var root = document.RootElement;
        Assert.Equal(await SchemaKeysAsync(), root.EnumerateObject().Select(member => member.Name));
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        var isJson = body.StartsWith('{') && !body.Contains("ud800", StringComparison.Ordinal);
        Assert.Equal(isJson || body.Length == 0 ? null : body, root.GetProperty("text").GetString());
        using var given = JsonDocument.Parse(isJson ? body : "null");
        Assert.True(JsonElement.DeepEquals(given.RootElement, root.GetProperty("body")), run.Output);
        Assert.Contains(isJson && body.Contains("25.00", StringComparison.Ordinal) ? "\"price\":25.00" : "\"body\":", run.Output, StringComparison.Ordinal);
    }

    // The document holds the body one level down, and is written to 64 levels: a deeper body is a text, never a failure.
    [Theory]
    [InlineData(63, true)]
    [InlineData(64, false)]
    [InlineData(65, false)]
    public async Task A_body_nested_too_deep_for_the_document_is_a_text(int depth, bool isJson)
    {
        var body = new string('[', depth) + new string(']', depth);
        using var mock = new LocalAnswers(404, body);
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var document = await JsonAsync(foundry, 2, Archive);

        Assert.Equal(isJson ? null : body, document.GetProperty("text").GetString());
        Assert.Equal(isJson ? JsonValueKind.Array : JsonValueKind.Null, document.GetProperty("body").ValueKind);
    }

    // A charset .NET refuses to decode, and a byte order mark, are no reason to lose the answer.
    [Theory]
    [InlineData("application/json; charset=utf-7", "")]
    [InlineData("application/json", "\uFEFF")]
    public async Task The_answer_is_read_whatever_its_charset_and_its_byte_order_mark(string mediaType, string mark)
    {
        using var mock = new LocalAnswers(404, mark + """{"code":"C"}""", mediaType);
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        Assert.Equal("C", (await JsonAsync(foundry, 2, Archive)).GetProperty("error").GetProperty("code").GetString());
    }

    // The reasons an agent may branch on: published, so none changes with the key of a message.
    [Theory]
    [InlineData("usage.foundry-url", null, Token)]
    [InlineData("usage.address", "ftp://foundry", Token)]
    [InlineData("usage.foundry-url-insecure", "http://foundry.example.com", Token)]
    [InlineData("call.connection", "https://foundry.example.com", "a\r\nX-Evil: 1")]
    public async Task With_json_a_connection_that_is_refused_is_told_in_the_document_by_its_reason(string reason, string? address, string token)
    {
        var variables = new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_TOKEN"] = token };
        if (address is not null)
        {
            variables["FOUNDRY_URL"] = address;
        }

        var run = await CliRun.In(variables, [.. Archive, "--json"]);

        Assert.Equal((1, string.Empty), (run.ExitCode, run.Errors));
        await AssertPublishedAsync(run.Output);
        using var document = JsonDocument.Parse(run.Output);
        Assert.Equal(reason, document.RootElement.GetProperty("refusal").GetProperty("reason").GetString());
        Assert.DoesNotContain("X-Evil", run.Output, StringComparison.Ordinal);
    }

    // What stopped the call is in the document too: the agent reads one output, and the error output stays empty.
    [Fact]
    public async Task With_json_a_call_that_is_not_made_is_told_in_the_document()
    {
        using var foundry = new LocalAnswers(200, Page(Nowhere()));

        var unavailable = await JsonAsync(foundry, 3, Archive);
        var refused = await JsonAsync(foundry, 1, [.. Archive, "--colour", "red"]);
        var unknown = await JsonAsync(foundry, 1, "call", "acme-payments", "refunds.archive", "pay_31Fz9c");

        Assert.Equal(("unavailable", JsonValueKind.Null, "MockUnreachable", "the mock does not answer"), Told(unavailable));
        Assert.Equal(("usage-error", JsonValueKind.Null, "CallArgumentRefused.Unknown", "the contract declares no field --colour in this operation"), Told(refused));
        Assert.Equal(("usage-error", JsonValueKind.Null, "OperationNotFound", "unknown operation refunds.archive: the contract in force of acme-payments does not name it"), Told(unknown));

        static (string?, JsonValueKind, string?, string?) Told(JsonElement document) => (
            document.GetProperty("outcome").GetString(), document.GetProperty("status").ValueKind,
            document.GetProperty("refusal").GetProperty("reason").GetString(), document.GetProperty("refusal").GetProperty("message").GetString());
    }

    [Fact]
    public async Task With_json_the_refusal_of_the_instance_keeps_its_reason()
    {
        using var named = new LocalAnswers(404, """{"reason":"ApiNotInCatalogue","detail":"no API"}""");
        using var bare = new LocalAnswers(500, "{}");

        Assert.Equal("ApiNotInCatalogue", (await JsonAsync(named, 1, Archive)).GetProperty("refusal").GetProperty("reason").GetString());
        Assert.Equal("FoundryRefused", (await JsonAsync(bare, 3, Archive)).GetProperty("refusal").GetProperty("reason").GetString());
    }

    // An instance whose catalogue was kept before it read the responses of the contracts, or an older instance: nothing could be told declared.
    [Theory]
    [InlineData("null", "Foundry has not read yet which responses the contract of acme-payments declares: nothing was sent. Try again after the next reading of the catalogue; if this lasts, Foundry cannot read that contract.")]
    [InlineData("missing", "this Foundry instance is older than the command line and does not say which responses the contract of acme-payments declares: nothing was sent. Update the instance.")]
    public async Task Without_the_responses_the_contract_declares_nothing_is_sent(string responses, string refusal)
    {
        using var mock = new LocalAnswers(200, "{}");
        var page = Page(mock.Address);
        using var foundry = new LocalAnswers(200, responses == "null"
            ? page.Replace(Responses, "null", StringComparison.Ordinal)
            : page.Replace("\"responses\":" + Responses + ",", string.Empty, StringComparison.Ordinal));

        var run = await CallAsync(foundry, Archive);

        Assert.Equal((3, string.Empty, refusal + "\n"), (run.ExitCode, run.Output, run.Errors));
        Assert.Empty(mock.Requests);
    }

    // --json is Foundry's before --, the contract's after it.
    [Fact]
    public async Task A_field_of_the_contract_named_json_is_written_after_the_separator()
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address, Field("query", "json", "string", required: false)));

        var sent = await JsonAsync(foundry, 0, "call", "acme-payments", "payments.archive", "--json", "--", "pay_31Fz9c", "--json", "x");
        var refused = await JsonAsync(foundry, 1, [.. Archive, "--json", "x"]);

        Assert.Equal("success", sent.GetProperty("outcome").GetString());
        Assert.Equal("POST /rest/acme-payments/2.3.0/payments/pay_31Fz9c/archive?json=x", Assert.Single(mock.Requests).Line);
        Assert.Equal("one value too many: x", refused.GetProperty("refusal").GetProperty("message").GetString());
    }

    [Fact]
    public async Task A_mock_or_an_instance_that_does_not_answer_is_not_available()
    {
        using var foundry = new LocalAnswers(200, Page(Nowhere()));

        var withoutMock = await CallAsync(foundry, Archive);
        var withoutFoundry = await CliRun.In(Variables(Nowhere()), Archive);

        Assert.Equal((3, string.Empty, "the mock does not answer\n"), (withoutMock.ExitCode, withoutMock.Output, withoutMock.Errors));
        Assert.Equal((3, string.Empty), (withoutFoundry.ExitCode, withoutFoundry.Output));
    }

    [Theory]
    [InlineData(500, 3)]
    [InlineData(401, 1)]
    public async Task The_refusal_of_the_instance_is_told_without_what_would_act_on_the_terminal(int status, int code)
    {
        using var foundry = new LocalAnswers(status, """{"detail":"refused\u001b[2J"}""");

        var run = await CallAsync(foundry, Archive);

        Assert.Equal((code, string.Empty), (run.ExitCode, run.Output));
        Assert.Contains("""refused\u001B[2J""", run.Errors, StringComparison.Ordinal);
        Assert.Equal("/api/portal/apis/acme-payments/operations/payments.archive", Assert.Single(foundry.Requests).Line.Split(' ')[1]);
    }

    // The token of the person is the instance's; the mock is a third party that receives no identity.
    [Fact]
    public async Task The_token_goes_to_the_instance_and_never_to_the_mock()
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        await CallAsync(foundry, Archive);

        Assert.Equal("Bearer " + Token, Assert.Single(foundry.Requests).Headers["Authorization"]);
        var sent = Assert.Single(mock.Requests);
        Assert.DoesNotContain(sent.Headers, header => header.Value.Contains(Token, StringComparison.Ordinal) || header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("""{"\u001b[2Jname":"a\u001b]0;title\u0007b\nc\u202Ed"}""", "application/json", """200 · \u001B[2Jname a\u001B]0;title\u0007b\u000Ac\u202Ed (mock)""")]
    [InlineData("<p>\u001b[31mno</p>\r\n", "text/html", """200 · <p>\u001B[31mno</p> (mock)""")]
    [InlineData("""{"\ud800":1}""", "application/json", """200 · {\ud800:1} (mock)""")]
    [InlineData("""{"at":"\ud800","city":"Orléans 🚲"}""", "application/json", """200 · {at:\ud800,city:Orléans 🚲} (mock)""")]
    public async Task What_would_act_on_the_terminal_is_shown_by_its_code(string body, string mediaType, string line)
    {
        using var mock = new LocalAnswers(200, body, mediaType);
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, Archive);

        Assert.Equal((0, line + "\n"), (run.ExitCode, run.Output.Replace("\"", string.Empty, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("", "200 (mock)")]
    [InlineData("""{"price":25.00,"paid":true,"note":null,"owner":{"name":"Ana","tags":{}},"items":[1,2,3]}""", "200 · price 25.00 · paid true · note null · owner.name Ana · owner.tags {} · items [3] (mock)")]
    [InlineData("[]", "200 · [0] (mock)")]
    public async Task The_answer_is_one_line_which_names_the_target(string body, string line)
    {
        using var mock = new LocalAnswers(200, body);
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, Archive);

        Assert.Equal(line + "\n", run.Output);
    }

    [Fact]
    public async Task The_arguments_go_where_the_contract_puts_them()
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address,
            Field("body", "billing", "object", required: false), Field("body", "billing.city", "string", required: true), Field("body", "tags", "array", required: false, items: "string"),
            Field("query", "version", "integer", required: false), Field("header", "X-Trace", "string", required: false)));

        var run = await CallAsync(foundry, "call", "acme-payments", "payments.archive", "a b", "--billing.city", "Orléans", "--tags=--x", "--tags", "-y", "--X-Trace", "t 1", "--", "--version", "3");

        Assert.True(run.ExitCode == 0, run.Described);
        var sent = Assert.Single(mock.Requests);
        Assert.Equal(("POST /rest/acme-payments/2.3.0/payments/a%20b/archive?version=3", """{"billing":{"city":"Orléans"},"tags":["--x","-y"]}""", "t 1"), (sent.Line, sent.Body, sent.Headers["X-Trace"]));
    }

    [Theory]
    [InlineData("--amount", "0", "--amount is under the bound of the contract, 1")]
    [InlineData("--amount", "100000000", "--amount is over the bound of the contract, 99999999")]
    [InlineData("--amount", "25.5", "--amount: the contract expects a value of type integer")]
    [InlineData("--currency", "XXX", "--currency: the contract admits only EUR, GBP")]
    [InlineData("--colour", "red", "the contract declares no field --colour in this operation")]
    [InlineData("--X-Trace", "a\nb", "--X-Trace cannot be sent: it holds a character an address or a header does not take")]
    [InlineData("--col\u001b[2J", "red", """the contract declares no field --col\u001B[2J in this operation""")]
    public async Task An_argument_the_contract_does_not_take_is_refused_before_anything_is_sent(string option, string value, string refusal)
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address,
            Field("body", "amount", "integer", required: false, rules: """{"values":[],"minimum":{"value":"1","exclusive":false},"maximum":{"value":"99999999","exclusive":false}}"""),
            Field("body", "currency", "string", required: false, rules: """{"values":["EUR","GBP"]}"""), Field("header", "X-Trace", "string", required: false)));

        var run = await CallAsync(foundry, [.. Archive, option, value]);

        Assert.Equal((1, string.Empty, refusal + "\n"), (run.ExitCode, run.Output, run.Errors));
        Assert.Empty(mock.Requests);
    }

    // The contract's own path, climbed out of, would reach another mock of the same Microcks.
    [Theory]
    [InlineData("..")]
    [InlineData("a/../../b")]
    public async Task A_value_that_would_lead_out_of_the_mock_is_not_sent(string value)
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, "call", "acme-payments", "payments.archive", value);

        Assert.Equal(1, run.ExitCode);
        Assert.Empty(mock.Requests);
    }

    // As foundry client generate --ops: an operation without operationId is not callable by its verb and path.
    [Fact]
    public async Task An_operation_the_contract_names_only_by_its_verb_and_path_is_unknown()
    {
        const string key = "POST /payments/{paymentId}/archive";
        using var foundry = new LocalAnswers(200, Page(Nowhere()).Replace("payments.archive", key, StringComparison.Ordinal));

        var run = await CallAsync(foundry, "call", "acme-payments", key, "pay_31Fz9c");

        Assert.Equal((1, "unknown operation " + key + ": the contract in force of acme-payments does not name it\n"), (run.ExitCode, run.Errors));
    }

    [Theory]
    [InlineData("Missing required parameter: '<api>'", "call")]
    [InlineData("Missing required parameters: '<api>', '<operation>'", "call", "--amount", "5")]
    [InlineData("Missing required parameter: '<operation>'", "call", "acme-payments", "--amount", "5")]
    [InlineData("Missing required parameter for option '--amount' (<value>)", "call", "acme-payments", "refunds.create", "--amount")]
    [InlineData("Missing required parameter for option '--amount' (<value>)", "call", "acme-payments", "refunds.create", "--amount", "--currency", "EUR")]
    public async Task A_command_line_foundry_call_does_not_accept_ends_with_its_own_usage_code(string refusal, params string[] arguments)
    {
        var run = await CliRun.Of(arguments);

        Assert.Equal((1, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith(refusal + "\nUsage: foundry call ", run.Errors, StringComparison.Ordinal);
    }

    // 0 says that the mock answered, but with --schema: a word the contract may take for its own never answers in place of the call.
    [Theory]
    [InlineData("--version", "3")]
    [InlineData("-V")]
    [InlineData("--version=true")]
    public async Task The_version_asked_after_the_operation_is_refused_and_nothing_is_sent(params string[] words)
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address, Field("query", "version", "integer", required: false)));

        var run = await CallAsync(foundry, [.. Archive, .. words]);

        Assert.Equal((1, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith("Option '" + words[0] + "' is not taken here: write '--' before the arguments of the contract", run.Errors, StringComparison.Ordinal);
        Assert.Empty(mock.Requests);
    }

    [Theory]
    [InlineData("-V3k")]
    [InlineData("-hello")]
    public async Task A_value_that_starts_as_a_short_flag_is_a_value(string value)
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, "call", "acme-payments", "payments.archive", value);

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.Equal("POST /rest/acme-payments/2.3.0/payments/" + value + "/archive", Assert.Single(mock.Requests).Line);
    }

    // What the client of the mock never sends is refused when the contract requires it, or the person gives it.
    [Theory]
    [InlineData("cookie", "session", true)]
    [InlineData("header", "Host", false, "--Host", "elsewhere.test")]
    [InlineData("header", "Cookie", false, "--Cookie", "a=b")]
    public async Task A_field_never_sent_to_the_mock_is_refused(string place, string name, bool required, params string[] words)
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(mock.Address, Field(place, name, "string", required)));

        var run = await CallAsync(foundry, [.. Archive, .. words]);

        Assert.Equal((1, string.Empty, "--" + name + " is a cookie or a header foundry call never sends\n"), (run.ExitCode, run.Output, run.Errors));
        Assert.Empty(mock.Requests);
    }

    [Fact]
    public async Task The_help_names_the_parameters_and_the_exit_codes()
    {
        var run = await CliRun.Of("call", "--help");

        Assert.Equal(0, run.ExitCode);
        Assert.Contains("<api> [<operation>] [<value>...] [--<field> <value>...]", string.Join(' ', run.Output.Split((char[])[' ', '\n'], StringSplitOptions.RemoveEmptyEntries)), StringComparison.Ordinal);
        Assert.All(run.Output.Split('\n'), line => Assert.True(line.Length <= 80, line));
    }

    private static Task<CliRun> CallAsync(LocalAnswers foundry, params string[] arguments) => CliRun.In(Variables(foundry.Address), arguments);

    /// <summary>The document of the call with <c>--json</c>, written alone, which ends with this exit code.</summary>
    private static async Task<JsonElement> JsonAsync(LocalAnswers foundry, int code, params string[] arguments)
    {
        var run = await CallAsync(foundry, arguments.Contains("--json") ? arguments : [.. arguments, "--json"]);
        Assert.Equal((code, string.Empty), (run.ExitCode, run.Errors));
        await AssertPublishedAsync(run.Output);
        using var document = JsonDocument.Parse(run.Output);
        return document.RootElement.Clone();
    }

    /// <summary>The document is one the published schema describes, its types included.</summary>
    private static async Task AssertPublishedAsync(string document)
    {
        using var written = JsonDocument.Parse(document);
        var schema = JsonSchema.FromText(await SchemaAsync(), new BuildOptions { SchemaRegistry = new SchemaRegistry() });
        Assert.True(schema.Evaluate(written.RootElement).IsValid, document);
    }

    private static Task<string> SchemaAsync() =>
        File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Cli", "call-answer.v1.json"), TestContext.Current.CancellationToken);

    /// <summary>The keys the published schema of the document requires, which are all those it names.</summary>
    private static async Task<IEnumerable<string>> SchemaKeysAsync()
    {
        using var document = JsonDocument.Parse(await SchemaAsync());
        var required = document.RootElement.GetProperty("required").EnumerateArray().Select(name => name.GetString()!).ToList();
        Assert.Equal(required, document.RootElement.GetProperty("properties").EnumerateObject().Select(property => property.Name));
        return required;
    }

    private static Dictionary<string, string> Variables(string foundry) => new() { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = foundry, ["FOUNDRY_TOKEN"] = Token };

    /// <summary>An address of the loopback nothing listens to.</summary>
    private static string Nowhere() => "http://127.0.0.1:" + ClientGenerateTests.FreePort();

    /// <summary>The page of <c>payments.archive</c>, owned by payments-team, its mock at this server.</summary>
    private static string Page(string mock, params string[] fields) =>
        $$$"""{"owner":{"kind":"team","teams":["payments-team"]},"mockUrl":{{{JsonSerializer.Serialize(mock + "/rest/acme-payments/2.3.0")}}},"operation":{"operation":"payments.archive","key":"POST /payments/{paymentId}/archive","responses":{{{Responses}}},"fields":[{{{string.Join(',', fields)}}}]}}""";

    private static string Field(string place, string name, string kind, bool required, string items = "", string rules = """{"values":[]}""") =>
        $$$"""{"place":"{{{place}}}","name":"{{{name}}}","required":{{{(required ? "true" : "false")}}},"type":{"kind":"{{{kind}}}","items":"{{{items}}}"},"rules":{{{rules}}}}""";
}
