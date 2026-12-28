using System.Text.Json;
using Foundry.IntegrationTest.Api;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry call &lt;api&gt; &lt;operation&gt; --schema</c> (P5.3) against a Foundry host whose catalogue holds the 14 operations of
/// acme-payments (<see cref="DiscoveryHost"/>); its Microcks is at an address where nothing answers, so a description that called the mock
/// would fail. One source for the page, its Markdown and the command (NFR-P05): <see cref="PageAndSchema"/> holds the document against both.
/// </summary>
public sealed class OperationSchemaTests
{
    // Walking skeleton of S1_L'agent lit les entrées, les sorties et les erreurs de refunds.create sans rien appeler (AC-01)
    [Fact]
    public async Task The_agent_reads_what_refunds_create_takes_and_gives_without_calling_it()
    {
        using var host = await DiscoveryHost.StartedAsync();

        var run = await CliRun.In(Variables(host), "call", "acme-payments", "refunds.create", "--schema");

        Assert.True(run.ExitCode == 0, run.Described);
        await PublishedDocument.ReadAsync("operation-schema", run.Output);
        Assert.Equal(
            """
            {"schemaVersion":1,"outcome":"described","api":"acme-payments","operation":"refunds.create","version":"2.3.0","key":"POST /payments/{paymentId}/refunds","description":null,
            "usage":"foundry call acme-payments refunds.create {paymentId} --amount {amount} --currency {currency} --reason {reason}","writeOption":"--allow-write",
            "inputs":[{"name":"paymentId","required":true,"place":"path","argument":"{paymentId}","type":"string","example":"pay_31Fz9c"},
            {"name":"amount","required":true,"place":"body","argument":"--amount","type":"integer","format":"int64","unit":"centimes","minimum":{"value":"1","exclusive":false},"maximum":{"value":"99999999","exclusive":false}},
            {"name":"currency","required":true,"place":"body","argument":"--currency","type":"string"},
            {"name":"reason","required":true,"place":"body","argument":"--reason","type":"string","values":["CUSTOMER_REQUEST","DUPLICATE","FRAUD"]}],
            "outputs":[{"status":"201","readable":true,"fields":[{"name":"refundId","required":true,"type":"string"},{"name":"status","required":true,"type":"string","values":["ACCEPTED","REFUSED","CANCELLED"]}],"content":true,"description":"The refund","type":"object"}],
            "errors":[{"status":"422","readable":true,"fields":[{"name":"code","required":true,"type":"string","values":["AMOUNT_EXCEEDS_PAYMENT"]},{"name":"message","required":true,"type":"string"}],"content":true,"description":"The refund is refused","type":"object"}],
            "notices":null,"refusal":null}

            """.ReplaceLineEndings(string.Empty) + "\n", run.Output);
        Assert.Equal(string.Empty, run.Errors);
    }

    // AC-02, AC-03: every operation of the contract, in the version in force before and after a pass that reads PARTIAL_SHIPMENT.
    [Fact]
    public async Task The_command_the_page_and_its_Markdown_say_the_same_of_every_operation()
    {
        using var host = await DiscoveryHost.StartedAsync();
        using var client = new HttpClient();

        Assert.DoesNotContain("PARTIAL_SHIPMENT", (await AssertTheSameAsync(client, host, "refunds.create")).Command.GetRawText(), StringComparison.Ordinal);
        await host.SeedAsync("2.4.0", contract => contract
            .Replace("DUPLICATE, FRAUD]", "DUPLICATE, FRAUD, PARTIAL_SHIPMENT]", StringComparison.Ordinal)
            .Replace("          enum: [CARD, SEPA_DEBIT]", "          enum: [CARD, SEPA_DEBIT]\n          description: How the customer pays\n          default: CARD\n          deprecated: true", StringComparison.Ordinal)
            .Replace("    NotFound:\n      description: Nothing of this identifier\n      content:\n        application/json:\n          schema:\n            $ref: '#/components/schemas/Error'", "    NotFound:\n      description: Nothing of this identifier\n      content:\n        application/json:\n          schema:\n            oneOf: [{$ref: '#/components/schemas/Error'}, {$ref: '#/components/schemas/RefundRefusal'}]", StringComparison.Ordinal)
            .Replace("        label:\n          type: string", "        label:\n          type: string\n          minLength: 1\n          maxLength: 40\n          pattern: '^[A-Z]'\n          example: Main\n        tags:\n          type: array\n          minItems: 1\n          maxItems: 3\n          items: {type: string}", StringComparison.Ordinal), TestContext.Current.CancellationToken);

        foreach (var operation in await OperationsAsync(client, host))
        {
            var (command, _, _) = await AssertTheSameAsync(client, host, operation);
            Assert.Equal("2.4.0", command.GetProperty("version").GetString());
            if (operation == "refunds.create")
            {
                Assert.Contains("PARTIAL_SHIPMENT", command.GetRawText(), StringComparison.Ordinal);
            }
            if (operation == "refunds.get")
            {
                var unknown = command.GetProperty("errors")[0];
                Assert.True(unknown.GetProperty("content").GetBoolean() && !unknown.TryGetProperty("type", out _));
            }
            if (operation == "payments.capture")
            {
                Assert.Empty(command.GetProperty("errors").EnumerateArray());
            }
        }
    }

    // The proof that the test above can fail: a value, a bound, a field, an error that one of the three alone says is a difference.
    [Theory]
    [InlineData("\"FRAUD\"", "\"FRAUD\",\"PARTIAL_SHIPMENT\"")]
    [InlineData("\"99999999\"", "\"100000\"")]
    [InlineData("\"name\":\"currency\"", "\"name\":\"devise\"")]
    [InlineData("\"AMOUNT_EXCEEDS_PAYMENT\"", "\"OTHER\"")]
    [InlineData("\"status\":\"422\"", "\"status\":\"409\"")]
    public async Task A_command_that_says_something_else_than_the_page_is_told(string said, string altered)
    {
        using var host = await DiscoveryHost.StartedAsync();
        using var client = new HttpClient();
        var (command, page, markdown) = await AssertTheSameAsync(client, host, "refunds.create");

        Assert.Contains(said, command.GetRawText(), StringComparison.Ordinal);
        using var divergent = JsonDocument.Parse(command.GetRawText().Replace(said, altered, StringComparison.Ordinal));

        Assert.NotEmpty(PageAndSchema.Differences(page, divergent.RootElement));
        Assert.NotEmpty(PageAndSchema.Missing(markdown, divergent.RootElement));
    }

    // AC-04: the reason, the message and the exit code of the call, but for what no call was going to send.
    [Theory]
    [InlineData("acme-payments", "refunds.archive")]
    [InlineData("acme-paiments", "refunds.create")]
    [InlineData("geo-referential", "refunds.create")]
    public async Task What_a_call_refuses_is_refused_alike(string api, string operation)
    {
        using var host = await DiscoveryHost.StartedAsync();

        var described = await CliRun.In(Variables(host), "call", api, operation, "--schema");
        var called = await CliRun.In(Variables(host), "call", api, operation, "--json");

        Assert.Equal((1, called.ExitCode, string.Empty), (described.ExitCode, 1, described.Errors));
        using var refused = JsonDocument.Parse(called.Output);
        Assert.Equal(refused.RootElement.GetProperty("refusal").GetRawText(), (await PublishedDocument.ReadAsync("operation-schema", described.Output)).GetProperty("refusal").GetRawText());
    }

    private static async Task<(JsonElement Command, JsonElement Page, string Markdown)> AssertTheSameAsync(HttpClient client, DiscoveryHost host, string operation)
    {
        var run = await CliRun.In(Variables(host), "call", "acme-payments", operation, "--schema");
        Assert.True(run.ExitCode == 0, run.Described);
        var command = await PublishedDocument.ReadAsync("operation-schema", run.Output);
        using var page = JsonDocument.Parse(await ReadAsync(client, host, "operations/" + operation));
        var markdown = await ReadAsync(client, host, "operations/" + operation + "/context.md");
        Assert.Empty(PageAndSchema.Differences(page.RootElement, command));
        Assert.Empty(PageAndSchema.Missing(markdown, command));
        return (command, page.RootElement.Clone(), markdown);
    }

    private static async Task<IReadOnlyList<string>> OperationsAsync(HttpClient client, DiscoveryHost host)
    {
        using var page = JsonDocument.Parse(await ReadAsync(client, host, "operations"));
        List<string> operations = [.. page.RootElement.GetProperty("operations").EnumerateArray().Select(operation => operation.GetProperty("operation").GetString()!)];
        Assert.Equal(14, operations.Count);
        return operations;
    }

    private static async Task<string> ReadAsync(HttpClient client, DiscoveryHost host, string address)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, host.Address + "api/portal/apis/acme-payments/" + address, "checkout-team");
        request.Headers.AcceptLanguage.ParseAdd("en");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    private static Dictionary<string, string> Variables(DiscoveryHost host) => new() { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_URL"] = host.Address };
}
