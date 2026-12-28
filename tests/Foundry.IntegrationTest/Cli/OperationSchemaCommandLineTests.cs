using System.Text.Json;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Decides for the edges of <c>foundry call --schema</c> (P5.3) the catalogue of <see cref="OperationSchemaTests"/> does not have: an instance
/// that does not know the responses, or is older, or does not answer; an operation no call takes; the options a description refuses;
/// and that no secret of the person is in the document. The instance is a server of the test's process.
/// </summary>
public sealed class OperationSchemaCommandLineTests
{
    private const string Token = "jeton-de-karim";
    private const string RecetteSecret = "secret-de-recette";
    private const string Answers = """[{"status":"200","readable":true,"type":null,"fields":[],"description":null},{"status":"422","readable":true,"type":{"kind":null,"items":null,"format":null,"unit":null},"fields":[]},{"status":"4XX","readable":false,"type":null,"fields":[]}]""";

    private static readonly string[] Archive = ["call", "acme-payments", "payments.archive", "--schema"];

    [Fact]
    public async Task A_response_without_content_one_without_a_single_type_and_one_Foundry_could_not_read_are_told_apart()
    {
        using var foundry = new LocalAnswers(200, Page());

        var document = await DescribedAsync(foundry, 0, Archive);

        Assert.Equal("""[{"status":"200","readable":true,"fields":[],"content":false}]""", document.GetProperty("outputs").GetRawText());
        Assert.Equal("""[{"status":"422","readable":true,"fields":[],"content":true},{"status":"4XX","readable":false,"fields":[]}]""", document.GetProperty("errors").GetRawText());
        Assert.Equal("GET /api/portal/apis/acme-payments/operations/payments.archive", Assert.Single(foundry.Requests).Line);
    }

    // AC-03: never an empty list for what Foundry does not know.
    [Theory]
    [InlineData("null", "OperationAnswersUnknown", "Foundry has not read yet what the responses")]
    [InlineData(null, "OperationAnswersNotServed", "this Foundry instance is older than the command line")]
    public async Task What_the_instance_does_not_know_of_the_responses_is_told(string? answers, string reason, string message)
    {
        using var foundry = new LocalAnswers(200, answers is null ? Page().Replace("\"answers\":" + Answers + ",", string.Empty, StringComparison.Ordinal) : Page().Replace(Answers, answers, StringComparison.Ordinal));

        var document = await DescribedAsync(foundry, 0, Archive);

        Assert.Equal((JsonValueKind.Null, JsonValueKind.Null), (document.GetProperty("outputs").ValueKind, document.GetProperty("errors").ValueKind));
        var notice = Assert.Single(document.GetProperty("notices").EnumerateArray());
        Assert.Equal(reason, notice.GetProperty("reason").GetString());
        Assert.StartsWith(message, notice.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_texts_of_the_fields_the_instance_has_not_read_yet_are_told_missing()
    {
        using var foundry = new LocalAnswers(200, Page().Replace("\"answers\":", "\"awaitsMeanings\":true,\"answers\":", StringComparison.Ordinal));

        Assert.Equal("OperationTextsUnknown", Assert.Single((await DescribedAsync(foundry, 0, Archive)).GetProperty("notices").EnumerateArray()).GetProperty("reason").GetString());
    }

    // The usage is one a person can type: what is optional between brackets, a field named as an option of Foundry after --, two of one name once.
    [Fact]
    public async Task The_usage_types_each_argument_as_foundry_call_takes_it()
    {
        using var foundry = new LocalAnswers(200, Page(
            Field("path", "paymentId", required: true), Field("query", "schema", required: false), Field("query", "at", required: false), Field("body", "at", required: true),
            Field("body", "billing", required: false, kind: "object"), Field("body", "billing.city", required: true), Field("cookie", "sid", required: false)));

        var document = await DescribedAsync(foundry, 0, Archive);

        Assert.Equal("foundry call acme-payments payments.archive {paymentId} -- [--schema {schema}] --at {at} [--billing.city {billing.city}]", document.GetProperty("usage").GetString());
        Assert.Equal(["{paymentId}", "--schema", "--at", "--at", null, "--billing.city", null],
            document.GetProperty("inputs").EnumerateArray().Select(input => input.TryGetProperty("argument", out var argument) ? argument.GetString() : null));
    }

    // Pasted in a shell, a name such as $filter stays itself; an array of plain values is typed once per item, one of objects once.
    [Fact]
    public async Task The_usage_quotes_a_name_for_the_shell_and_repeats_an_array_of_plain_values()
    {
        using var foundry = new LocalAnswers(200, Page(
            Field("query", "$filter", required: true), Field("body", "tags", required: true, kind: "array", items: "string"),
            Field("body", "codes", required: false, kind: "array", items: "integer"), Field("body", "lines", required: true, kind: "array", items: "object")));

        var document = await DescribedAsync(foundry, 0, Archive);

        Assert.Equal(
            "foundry call acme-payments payments.archive {paymentId} '--$filter' {$filter} --tags {tags} [--tags {tags}]... [--codes {codes}]... --lines {lines}",
            document.GetProperty("usage").GetString());
        Assert.Equal("--$filter", document.GetProperty("inputs")[0].GetProperty("argument").GetString());
    }

    [Fact]
    public async Task An_operation_no_call_takes_has_no_usage_and_one_that_reads_needs_no_option()
    {
        using var foundry = new LocalAnswers(200, Page(Field("path", "paymentId", required: true), Field("cookie", "sid", required: true)).Replace("POST /", "GET /", StringComparison.Ordinal));

        var document = await DescribedAsync(foundry, 0, Archive);

        Assert.Equal((JsonValueKind.Null, JsonValueKind.Null), (document.GetProperty("usage").ValueKind, document.GetProperty("writeOption").ValueKind));
    }

    // 0 says that something was described: a value for the contract is refused rather than left out, as the person meant a call.
    [Theory]
    [InlineData("call.schemaAlone", "call", "acme-payments", "payments.archive", "pay_31Fz9c", "--schema")]
    [InlineData("call.schemaAlone", "call", "acme-payments", "payments.archive", "--schema", "x")]
    [InlineData("call.schemaAlone", "call", "acme-payments", "payments.archive", "--schema", "--amount", "5")]
    [InlineData("call.schemaOperation", "call", "acme-payments", "--schema")]
    [InlineData("call.target", "call", "acme-payments", "payments.archive", "--schema", "--target", "production")]
    public async Task What_is_no_description_of_one_operation_is_refused_and_nothing_is_asked(string reason, params string[] typed)
    {
        using var foundry = new LocalAnswers(200, Page());

        var document = await DescribedAsync(foundry, 1, typed);

        Assert.Equal(("usage-error", reason), (document.GetProperty("outcome").GetString(), document.GetProperty("refusal").GetProperty("reason").GetString()));
        Assert.Empty(foundry.Requests);
    }

    // --schema is Foundry's before --, the contract's after it.
    [Fact]
    public async Task A_field_of_the_contract_named_schema_is_sent_after_the_separator()
    {
        using var mock = new LocalAnswers(200, "{}");
        using var foundry = new LocalAnswers(200, Page(Field("path", "paymentId", required: true), Field("query", "schema", required: false)).Replace("http://mock.invalid", mock.Address, StringComparison.Ordinal));

        var run = await CliRun.In(Variables(foundry), "call", "acme-payments", "payments.archive", "pay_1", "--", "--schema", "x");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.EndsWith("?schema=x", Assert.Single(mock.Requests).Line, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(500, "{}", "FoundryRefused")]
    [InlineData(200, "<html>sign in</html>", "CatalogueAnswerUnreadable")]
    [InlineData(200, "{}", "CatalogueAnswerUnreadable")]
    public async Task An_instance_that_gives_no_page_makes_the_description_unavailable(int status, string body, string reason)
    {
        using var foundry = new LocalAnswers(status, body);

        var document = await DescribedAsync(foundry, 3, Archive);

        Assert.Equal(("unavailable", reason), (document.GetProperty("outcome").GetString(), document.GetProperty("refusal").GetProperty("reason").GetString()));
    }

    /// <summary>The document of the description, valid against its schema, alone, with this exit code, and without any secret of the person nor an address.</summary>
    private static async Task<JsonElement> DescribedAsync(LocalAnswers foundry, int code, params string[] typed)
    {
        var run = await CliRun.In(Variables(foundry), typed);

        Assert.Equal((code, string.Empty), (run.ExitCode, run.Errors));
        Assert.All((string[])[Token, RecetteSecret, "http"], secret => Assert.DoesNotContain(secret, run.Output, StringComparison.Ordinal));
        return await PublishedDocument.ReadAsync("operation-schema", run.Output);
    }

    private static Dictionary<string, string> Variables(LocalAnswers foundry) => new()
    {
        ["LANG"] = "en_US.UTF-8",
        ["FOUNDRY_URL"] = foundry.Address,
        ["FOUNDRY_TOKEN"] = Token,
        ["FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS"] = RecetteSecret,
    };

    /// <summary>The page of <c>payments.archive</c>, owned by payments-team.</summary>
    private static string Page(params string[] fields) =>
        $$$"""{"version":"2.3.0","owner":{"kind":"team","teams":["payments-team"]},"mockUrl":"http://mock.invalid/rest/acme-payments/2.3.0","operation":{"operation":"payments.archive","key":"POST /payments/{paymentId}/archive","responses":["200","4XX"],"answers":{{{Answers}}},"fields":[{{{string.Join(',', fields)}}}]}}""";

    private static string Field(string place, string name, bool required, string kind = "string", string? items = null) =>
        $$$"""{"place":"{{{place}}}","name":"{{{name}}}","required":{{{(required ? "true" : "false")}}},"type":{"kind":"{{{kind}}}","items":{{{(items is null ? "null" : $"\"{items}\"")}}},"format":null,"unit":null},"rules":{"values":[]}}""";
}
