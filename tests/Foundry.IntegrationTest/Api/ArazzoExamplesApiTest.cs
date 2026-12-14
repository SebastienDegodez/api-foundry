using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The examples of an existing Arazzo (EP-014-S03, E3.8), with the real adapters: the Arazzo reader after the
/// <c>arazzo-1.1</c> check, the readings of Order API 1.3, the seed of journeys-team, the APIExamples writer and the
/// proposal. The contract of <c>arazzo-examples</c> holds the accepted examples of the creation and the payment only (201,
/// a proposal of the others); that of <c>arazzo-order-flow</c> one for every step (200, nothing proposed). A hostile or
/// missing document is refused, never a server error (§11 Données).
/// </summary>
public sealed class ArazzoExamplesApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Examples = "reference/arazzo-examples/";
    private const string PlaceAndPay = Examples + "place-and-pay-an-order.arazzo.yaml";

    [Fact]
    public async Task Each_step_receives_an_example_and_the_new_ones_are_proposed()
    {
        var (status, answer, location) = await Complete(Form(Examples + "order-api-1.3.yaml", File.ReadAllBytes(Simulation(PlaceAndPay)), "place-and-pay-an-order.arazzo.yaml"));

        Assert.Equal(HttpStatusCode.Created, status);
        var steps = answer.GetProperty("examples").GetProperty("workflows")[0].GetProperty("steps").EnumerateArray()
            .Select(step => (step.GetProperty("stepId").GetString(), step.GetProperty("example").GetString(), step.GetProperty("reuse").GetString())).ToList();
        Assert.Equal(
            [("createOrder", "commande-creee", "reused"), ("payOrder", "paiement-accepte", "reused"),
                ("getOrder", "arazzo place-and-pay-an-order getOrder", "designed"), ("getPayment", "arazzo place-and-pay-an-order getPayment", "designed")],
            steps);
        Assert.True(answer.GetProperty("examples").GetProperty("submitted").GetBoolean());
        Assert.Equal(["arazzo", "arazzo"], answer.GetProperty("proposal").GetProperty("items").EnumerateArray().Select(item => item.GetProperty("technique").GetString()));
        Assert.Equal("/api/proposals/" + answer.GetProperty("proposal").GetProperty("proposalId").GetString(), location);
    }

    [Fact]
    public async Task Steps_the_contract_already_covers_reuse_their_examples_and_nothing_is_proposed()
    {
        var (status, answer, _) = await Complete(Form("reference/arazzo-order-flow/order-api-1.3.yaml", File.ReadAllBytes(Simulation(PlaceAndPay)), "place-and-pay-an-order.arazzo.yaml"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(["commande-creee", "paiement-accepte", "commande-payee", "paiement-lu"],
            answer.GetProperty("examples").GetProperty("workflows")[0].GetProperty("steps").EnumerateArray().Select(step => step.GetProperty("example").GetString()));
        Assert.False(answer.GetProperty("examples").GetProperty("submitted").GetBoolean());
        Assert.Equal(JsonValueKind.Null, answer.GetProperty("proposal").ValueKind);
    }

    [Fact]
    public async Task A_request_without_Arazzo_document_is_a_bad_request()
    {
        var form = new MultipartFormDataContent { { new ByteArrayContent(File.ReadAllBytes(Simulation(Examples + "order-api-1.3.yaml"))), "contract", "order-api-1.3.yaml" } };

        var (status, refusal, _) = await Complete(form);

        Assert.Equal((HttpStatusCode.BadRequest, "ArazzoFileMissing"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("latin", "not UTF-8 text")]
    [InlineData("large", "larger than 1 MiB")]
    public async Task A_document_refused_before_it_is_read_names_why_after_its_name(string hostile, string why)
    {
        byte[] document = hostile == "latin" ? [(byte)'a', (byte)'r', 0xE9, 0xFF] : Encoding.UTF8.GetBytes("#" + new string('x', Largest));

        var (status, refusal, _) = await Complete(Form(Examples + "order-api-1.3.yaml", document, "hostile.arazzo.yaml"));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ArazzoNotReadable"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["hostile.arazzo.yaml", why], refusal.GetProperty("parameters").Strings());
    }

    [Theory]
    [InlineData("arazzo: [")]
    [InlineData("deep")]
    [InlineData("latin")]
    [InlineData("large")]
    public async Task A_hostile_Arazzo_document_is_unreadable_never_a_server_error(string hostile)
    {
        byte[] document = hostile switch
        {
            "deep" => Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("a: ", 60)) + "b"),
            "latin" => [(byte)'a', (byte)'r', 0xE9, 0xFF],
            "large" => Encoding.UTF8.GetBytes("#" + new string('x', 1_048_576)),
            _ => Encoding.UTF8.GetBytes(hostile),
        };

        var (status, refusal, _) = await Complete(Form(Examples + "order-api-1.3.yaml", document, "hostile.arazzo.yaml"));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ArazzoNotReadable"), (status, Proposals.Refusal(refusal)));
        Assert.StartsWith("hostile.arazzo.yaml is not an Arazzo document Foundry can read: ", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_document_of_one_mebibyte_is_read()
    {
        var (status, _, _) = await Complete(Form(Examples + "order-api-1.3.yaml", Padded(Largest), "place-and-pay-an-order.arazzo.yaml"));

        Assert.Equal(HttpStatusCode.Created, status);
    }

    [Fact]
    public async Task A_document_sent_without_a_name_is_named_as_a_workflow()
    {
        var arazzo = new ByteArrayContent([(byte)'a', (byte)'r', 0xE9, 0xFF]);
        arazzo.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"arazzo\"", FileName = "\" \"" };
        var form = new MultipartFormDataContent { { new ByteArrayContent(File.ReadAllBytes(Simulation(Examples + "order-api-1.3.yaml"))), "contract", "order-api-1.3.yaml" } };
        form.Add(arazzo);

        var (status, refusal, _) = await Complete(form);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ArazzoNotReadable"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("workflow.arazzo.yaml", refusal.GetProperty("parameters")[0].GetString());
    }

    [Fact]
    public async Task A_step_without_operation_is_flagged_and_nothing_is_proposed()
    {
        const string ShortPath = "arazzo: 1.1.0\ninfo: {title: t, version: 1.0.0}\nsourceDescriptions: [{name: order-api, url: ../order-api-1.3.yaml}]\n"
            + "workflows:\n  - workflowId: w\n    steps:\n      - {stepId: s, operationPath: x}\n";

        var (status, answer, _) = await Complete(Form(Examples + "order-api-1.3.yaml", Encoding.UTF8.GetBytes(ShortPath), "short-path.arazzo.yaml"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("NoOperation", answer.GetProperty("examples").GetProperty("workflows")[0].GetProperty("steps")[0].GetProperty("flag").GetString());
    }

    /// <summary>The largest Arazzo document read, in bytes.</summary>
    private const int Largest = 1_048_576;

    /// <summary>The place-and-pay workflow, a YAML comment at its end making it that many bytes long.</summary>
    private static byte[] Padded(int length)
    {
        var document = File.ReadAllBytes(Simulation(PlaceAndPay));
        return [.. document, .. "\n#"u8, .. Enumerable.Repeat((byte)'x', length - document.Length - 2)];
    }

    private static string Simulation(string path) => Containers.SharedInfrastructure.Simulation(path);

    private static MultipartFormDataContent Form(string contract, byte[] arazzo, string name) => new()
    {
        { new ByteArrayContent(File.ReadAllBytes(Simulation(contract))), "contract", "order-api-1.3.yaml" },
        { new ByteArrayContent(arazzo), "arazzo", name },
    };

    private async Task<(HttpStatusCode Status, JsonElement Body, string? Location)> Complete(HttpContent content)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Post, "/api/workflows/arazzo-examples", "journeys-team");
        request.Content = content;
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone(), response.Headers.Location?.ToString());
    }
}
