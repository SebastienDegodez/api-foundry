using System.Text.Json;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Decides for the edges of <c>foundry call</c> no mock of a contract reaches: the exit codes (1 refused before anything is
/// sent, 2 refused by the mock, 3 not available), what a terminal is never sent, whom the person's token goes to, and how the
/// command line reads the arguments of a contract. The instance and the mock are servers of the test's process.
/// </summary>
public sealed class CallCommandLineTests
{
    private const string Token = "jeton-de-karim";

    private static readonly string[] Archive = ["call", "acme-payments", "payments.archive", "pay_31Fz9c"];

    [Theory]
    [InlineData(200, 0)]
    [InlineData(404, 2)]
    [InlineData(422, 2)]
    [InlineData(500, 3)]
    [InlineData(503, 3)]
    public async Task The_exit_code_tells_what_the_mock_answered_and_the_answer_is_shown(int status, int code)
    {
        using var mock = new LocalAnswers(status, """{"code":"x"}""");
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, Archive);

        Assert.Equal((code, status + " code x (mock)\n", string.Empty), (run.ExitCode, run.Output, run.Errors));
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
    [InlineData("""{"\u001b[2Jname":"a\u001b]0;title\u0007b\nc\u202Ed"}""", "application/json", """200 \u001B[2Jname a\u001B]0;title\u0007b\u000Ac\u202Ed (mock)""")]
    [InlineData("<p>\u001b[31mno</p>\r\n", "text/html", """200 <p>\u001B[31mno</p> (mock)""")]
    [InlineData("""{"\ud800":1}""", "application/json", """200 {\ud800:1} (mock)""")]
    [InlineData("""{"at":"\ud800","city":"Orléans 🚲"}""", "application/json", """200 at \ud800 · city Orléans 🚲 (mock)""")]
    public async Task What_would_act_on_the_terminal_is_shown_by_its_code(string body, string mediaType, string line)
    {
        using var mock = new LocalAnswers(200, body, mediaType);
        using var foundry = new LocalAnswers(200, Page(mock.Address));

        var run = await CallAsync(foundry, Archive);

        Assert.Equal((0, line + "\n"), (run.ExitCode, run.Output.Replace("\"", string.Empty, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("", "200 (mock)")]
    [InlineData("""{"price":25.00,"paid":true,"note":null,"owner":{"name":"Ana","tags":{}},"items":[1,2,3]}""", "200 price 25.00 · paid true · note null · owner.name Ana · owner.tags {} · items [3] (mock)")]
    [InlineData("[]", "200 [0] (mock)")]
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
    [InlineData("Missing required parameters: '<api>', '<operation>'", "call")]
    [InlineData("Missing required parameter: '<operation>'", "call", "acme-payments")]
    [InlineData("Missing required parameter for option '--amount' (<value>)", "call", "acme-payments", "refunds.create", "--amount")]
    [InlineData("Missing required parameter for option '--amount' (<value>)", "call", "acme-payments", "refunds.create", "--amount", "--currency", "EUR")]
    public async Task A_command_line_foundry_call_does_not_accept_ends_with_its_own_usage_code(string refusal, params string[] arguments)
    {
        var run = await CliRun.Of(arguments);

        Assert.Equal((1, string.Empty), (run.ExitCode, run.Output));
        Assert.StartsWith(refusal + "\nUsage: foundry call ", run.Errors, StringComparison.Ordinal);
    }

    // 0 says that the mock answered: a word the contract may take for its own never answers in place of the call.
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
        Assert.Contains("<api> <operation> [<value>...] [--<field> <value>...]", string.Join(' ', run.Output.Split((char[])[' ', '\n'], StringSplitOptions.RemoveEmptyEntries)), StringComparison.Ordinal);
        Assert.All(run.Output.Split('\n'), line => Assert.True(line.Length <= 80, line));
    }

    private static Task<CliRun> CallAsync(LocalAnswers foundry, params string[] arguments) => CliRun.In(Variables(foundry.Address), arguments);

    private static Dictionary<string, string> Variables(string foundry) => new() { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = foundry, ["FOUNDRY_TOKEN"] = Token };

    /// <summary>An address of the loopback nothing listens to.</summary>
    private static string Nowhere() => "http://127.0.0.1:" + ClientGenerateTests.FreePort();

    /// <summary>The page of <c>payments.archive</c>, owned by payments-team, its mock at this server.</summary>
    private static string Page(string mock, params string[] fields) =>
        $$$"""{"owner":{"kind":"team","teams":["payments-team"]},"mockUrl":{{{JsonSerializer.Serialize(mock + "/rest/acme-payments/2.3.0")}}},"operation":{"operation":"payments.archive","key":"POST /payments/{paymentId}/archive","fields":[{{{string.Join(',', fields)}}}]}}""";

    private static string Field(string place, string name, string kind, bool required, string items = "", string rules = """{"values":[]}""") =>
        $$$"""{"place":"{{{place}}}","name":"{{{name}}}","required":{{{(required ? "true" : "false")}}},"type":{"kind":"{{{kind}}}","items":"{{{items}}}"},"rules":{{{rules}}}}""";
}
