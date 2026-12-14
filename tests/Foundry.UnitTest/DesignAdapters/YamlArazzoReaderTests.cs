using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.DesignAdapters;

/// <summary>
/// The bounded reading of an existing Arazzo document (E3.8, §11 Données): the reference
/// <c>payer-une-commande.arazzo.yaml</c> read step by step, and every hostile document refused with
/// <see cref="ArazzoNotReadableException"/>, never fetched nor followed.
/// </summary>
public sealed class YamlArazzoReaderTests
{
    private readonly YamlArazzoReader reader = new();

    [Fact]
    public async Task ReadsEachStepOfTheReferenceWorkflow()
    {
        var read = await reader.ReadAsync(Document(Contracts.Text("reference/arazzo-order-flow/payer-une-commande.arazzo.yaml")), TestContext.Current.CancellationToken);

        var workflow = Assert.Single(read.Workflows);
        Assert.Equal("payer-une-commande", workflow.WorkflowId);
        var steps = workflow.Steps;
        Assert.Equal(["createOrder", "payOrder", "getOrder", "getPayment"], steps.Select(step => step.StepId));
        Assert.Equal("payOrder", steps[1].Call.Operation.Identifier);
        Assert.Equal([KeyValuePair.Create("orderId", "$steps.createOrder.outputs.orderId")], steps[1].Call.Exchange.Parameters);
        Assert.Equal([KeyValuePair.Create("orderId", "$response.body#/id")], steps[0].Call.Exchange.Results.Outputs);
        Assert.Equal(["$statusCode == 200", "$response.body#/status == 'PAID'"], steps[2].Call.Exchange.Results.Criteria);
    }

    [Fact]
    public async Task ReadsAnOperationPathAndNeverFetchesTheSourceDescription()
    {
        var read = await reader.ReadAsync(Document(Valid("http://169.254.169.254/latest/meta-data", Indented($"""
              - stepId: read
                operationPath: '{"{"}$sourceDescriptions.order-api.url{"}"}#/paths/~1orders~1{"{"}orderId{"}"}/get'
                parameters:
                  - reference: $components.parameters.orderId
                  - name: orderId
                    in: path
                    value: '{new string('x', 301)}'
            """))), TestContext.Current.CancellationToken);

        var step = read.Workflows[0].Steps[0];
        Assert.Equal("{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get", step.Call.Operation.Path);
        Assert.Null(step.Call.Operation.Identifier);
        Assert.Empty(step.Call.Exchange.Parameters);
    }

    [Fact]
    public async Task ReadsTheSourceDescriptionsAndEachOperationAsWrittenAndALiteralNumber()
    {
        var content = Valid("../order-api-1.3.yaml", Indented("""
              - stepId: pay
                operationId: $sourceDescriptions.payments-api.payOrder
              - stepId: path
                operationPath: '{$sourceDescriptions.payments-api.url}#/paths/~1payments/post'
              - stepId: read
                operationId: $sourceDescriptions.order-api.getOrder
                parameters:
                  - name: page
                    in: query
                    value: 3
            """)).Replace("    type: openapi\n", """
                type: openapi
              - name: payments-api
                url: ../payments-api.yaml
                type: openapi

            """, StringComparison.Ordinal);

        var read = await reader.ReadAsync(Document(content), TestContext.Current.CancellationToken);
        var steps = read.Workflows[0].Steps;

        Assert.Equal([new WrittenSource("order-api", "../order-api-1.3.yaml"), new WrittenSource("payments-api", "../payments-api.yaml")], read.Sources);
        Assert.Equal("$sourceDescriptions.payments-api.payOrder", steps[0].Call.Operation.Identifier);
        Assert.Equal("{$sourceDescriptions.payments-api.url}#/paths/~1payments/post", steps[1].Call.Operation.Path);
        Assert.Equal("$sourceDescriptions.order-api.getOrder", steps[2].Call.Operation.Identifier);
        Assert.Equal([KeyValuePair.Create("page", "3")], steps[2].Call.Exchange.Parameters);
    }

    [Fact]
    public async Task RefusesADocumentLargerThanOneMebibyte()
    {
        var large = Valid("../order-api-1.3.yaml", string.Empty) + "#" + new string('x', YamlArazzoReader.Largest);

        Assert.Equal(["larger than 1 MiB"], (await RefusedAsync(large)).Findings);
    }

    [Fact]
    public async Task ReadsADocumentOfExactlyOneMebibyte()
    {
        var valid = Valid("../order-api-1.3.yaml", string.Empty) + "#";

        var read = await reader.ReadAsync(Document(valid + new string('x', YamlArazzoReader.Largest - valid.Length)), TestContext.Current.CancellationToken);

        Assert.Equal("place-and-pay", Assert.Single(read.Workflows).WorkflowId);
    }

    [Fact]
    public async Task ReadsADocumentThirtyTwoLevelsDeepAndRefusesOneLevelMoreSayingWhy()
    {
        var deep = (int levels) => Valid("../order-api-1.3.yaml", string.Empty)
            + "x-deep: " + string.Concat(Enumerable.Repeat("{a: ", levels - 1)) + "1" + new string('}', levels - 1) + "\n";

        Assert.Single((await reader.ReadAsync(Document(deep(YamlArazzoReader.Deepest)), TestContext.Current.CancellationToken)).Workflows);
        Assert.Equal(["not YAML or JSON, or deeper than 32 levels"], (await RefusedAsync(deep(YamlArazzoReader.Deepest + 1))).Findings);
    }

    [Theory]
    [InlineData(YamlArazzoReader.Longest, true)]
    [InlineData(YamlArazzoReader.Longest + 1, false)]
    public async Task ReadsAnIdentifierOrAnAddressOfUpToThreeHundredCharactersAndALongerOneAsEmpty(int length, bool read)
    {
        var (url, workflowId, stepId) = (new string('u', length), new string('w', length), new string('s', length));
        var content = Valid(url, $"      - stepId: {stepId}\n        operationId: createOrder\n")
            .Replace("workflowId: place-and-pay", "workflowId: " + workflowId, StringComparison.Ordinal);

        var written = await reader.ReadAsync(Document(content), TestContext.Current.CancellationToken);

        var workflow = Assert.Single(written.Workflows);
        Assert.Equal(read ? (url, workflowId, stepId) : ("", "", ""), (written.Sources[0].Url, workflow.WorkflowId, workflow.Steps[0].StepId));
    }

    [Fact]
    public async Task RefusesADocumentThatIsNotYamlOrTooDeep()
    {
        Assert.NotEmpty((await RefusedAsync("arazzo: [unclosed")).Findings);
        Assert.NotEmpty((await RefusedAsync(string.Concat(Enumerable.Repeat("a: ", 40)) + "b")).Findings);
        Assert.Equal(["not a mapping"], (await RefusedAsync("- a list")).Findings);
    }

    [Fact]
    public async Task RefusesAnAliasBombOfAFewHundredBytes()
    {
        var thirty = (string item) => "[" + string.Join(", ", Enumerable.Repeat(item, 30)) + "]";
        var bomb = "x-bomb:\n  l0: &a0 " + thirty("x") + "\n  l1: &a1 " + thirty("*a0") + "\n  l2: &a2 " + thirty("*a1") + "\n  l3: " + thirty("*a2") + "\n";

        Assert.True(bomb.Length < 1000);
        Assert.NotEmpty((await RefusedAsync(bomb)).Findings);
    }

    [Fact]
    public async Task RefusesADocumentThatFailsTheArazzoCheck()
    {
        var refusal = await RefusedAsync("""
            arazzo: 1.1.0
            info:
              title: Broken
              version: 1.0.0
            sourceDescriptions:
              - name: order-api
                url: ../order-api-1.3.yaml
            workflows:
              - workflowId: broken
                steps:
                  - stepId: read
                    operationId: getOrder
                    parameters:
                      - name: orderId
                        in: path
                        value: $steps.missing.outputs.orderId
            """);

        Assert.Equal("place-and-pay.arazzo.yaml", refusal.Document);
        Assert.Contains(refusal.Findings, finding => finding.Contains("$steps.missing.outputs.orderId", StringComparison.Ordinal));
        Assert.InRange(refusal.Findings.Count, 1, YamlArazzoReader.MostFindings);
    }

    [Fact]
    public async Task EverySourceDescriptionIsReadPastTheTwentieth()
    {
        var extra = string.Concat(Enumerable.Range(1, 24).Select(index => $"  - name: api-{index}\n    url: ../api-{index}.yaml\n    type: openapi\n"));
        var content = Valid("../order-api-1.3.yaml", string.Empty).Replace("    type: openapi\n", "    type: openapi\n" + extra, StringComparison.Ordinal);

        var sources = (await reader.ReadAsync(Document(content), TestContext.Current.CancellationToken)).Sources;

        Assert.Equal(25, sources.Count);
        Assert.Equal(new WrittenSource("api-24", "../api-24.yaml"), sources[^1]);
    }

    [Fact]
    public async Task AKeyWrittenTwiceIsRefused() =>
        Assert.NotEmpty((await RefusedAsync(Valid("../order-api-1.3.yaml", string.Empty) + "workflows: []\n")).Findings);

    [Fact]
    public async Task ADocumentIsRequired() => await Assert.ThrowsAsync<ArgumentNullException>("document", async () => await reader.ReadAsync(null!, TestContext.Current.CancellationToken));

    private async Task<ArazzoNotReadableException> RefusedAsync(string content) =>
        await Assert.ThrowsAsync<ArazzoNotReadableException>(async () => await reader.ReadAsync(Document(content), TestContext.Current.CancellationToken));

    private static ArazzoDocument Document(string content) => new("place-and-pay.arazzo.yaml", content);

    /// <summary>Four spaces before each line.</summary>
    private static string Indented(string steps) =>
        string.Concat(steps.Split('\n').Select(line => "    " + line + "\n"));

    private static string Valid(string url, string steps) =>
        $"""
        arazzo: 1.1.0
        info:
          title: Place and pay
          version: 1.0.0
        sourceDescriptions:
          - name: order-api
            url: {url}
            type: openapi
        workflows:
          - workflowId: place-and-pay
            steps:

        """ + (steps.Length == 0 ? "      - stepId: create\n        operationId: createOrder\n" : steps);
}
