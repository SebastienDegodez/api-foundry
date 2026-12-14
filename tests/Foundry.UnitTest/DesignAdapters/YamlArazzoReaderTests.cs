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


    [Fact]
    public async Task The_async_reader_reads_the_workflows_the_sync_reader_reads()
    {
        var document = Document(Contracts.Text("reference/arazzo-order-flow/payer-une-commande.arazzo.yaml"));

        var read = await reader.ReadAsync(document, TestContext.Current.CancellationToken);

        Assert.Equal(reader.Read(document).Workflows.Single().WorkflowId, read.Workflows.Single().WorkflowId);
    }

    private readonly YamlArazzoReader reader = new();

    [Fact]
    public void ReadsEachStepOfTheReferenceWorkflow()
    {
        var read = reader.Read(Document(Contracts.Text("reference/arazzo-order-flow/payer-une-commande.arazzo.yaml")));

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
    public void ReadsAnOperationPathAndNeverFetchesTheSourceDescription()
    {
        var read = reader.Read(Document(Valid("http://169.254.169.254/latest/meta-data", Indented($"""
              - stepId: read
                operationPath: '{"{"}$sourceDescriptions.order-api.url{"}"}#/paths/~1orders~1{"{"}orderId{"}"}/get'
                parameters:
                  - reference: $components.parameters.orderId
                  - name: orderId
                    in: path
                    value: '{new string('x', 301)}'
            """))));

        var step = read.Workflows[0].Steps[0];
        Assert.Equal("{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get", step.Call.Operation.Path);
        Assert.Null(step.Call.Operation.Identifier);
        Assert.Empty(step.Call.Exchange.Parameters);
    }

    [Fact]
    public void ReadsTheSourceDescriptionsAndEachOperationAsWrittenAndALiteralNumber()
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

        var read = reader.Read(Document(content));
        var steps = read.Workflows[0].Steps;

        Assert.Equal([new WrittenSource("order-api", "../order-api-1.3.yaml"), new WrittenSource("payments-api", "../payments-api.yaml")], read.Sources);
        Assert.Equal("$sourceDescriptions.payments-api.payOrder", steps[0].Call.Operation.Identifier);
        Assert.Equal("{$sourceDescriptions.payments-api.url}#/paths/~1payments/post", steps[1].Call.Operation.Path);
        Assert.Equal("$sourceDescriptions.order-api.getOrder", steps[2].Call.Operation.Identifier);
        Assert.Equal([KeyValuePair.Create("page", "3")], steps[2].Call.Exchange.Parameters);
    }

    [Fact]
    public void RefusesADocumentLargerThanOneMebibyte()
    {
        var large = Valid("../order-api-1.3.yaml", string.Empty) + "#" + new string('x', YamlArazzoReader.Largest);

        Assert.Equal(["larger than 1 MiB"], Refused(large).Findings);
    }

    [Fact]
    public void ReadsADocumentOfExactlyOneMebibyte()
    {
        var valid = Valid("../order-api-1.3.yaml", string.Empty) + "#";

        var read = reader.Read(Document(valid + new string('x', YamlArazzoReader.Largest - valid.Length)));

        Assert.Equal("place-and-pay", Assert.Single(read.Workflows).WorkflowId);
    }

    [Fact]
    public void ReadsADocumentThirtyTwoLevelsDeepAndRefusesOneLevelMoreSayingWhy()
    {
        var deep = (int levels) => Valid("../order-api-1.3.yaml", string.Empty)
            + "x-deep: " + string.Concat(Enumerable.Repeat("{a: ", levels - 1)) + "1" + new string('}', levels - 1) + "\n";

        Assert.Single(reader.Read(Document(deep(YamlArazzoReader.Deepest))).Workflows);
        Assert.Equal(["not YAML or JSON, or deeper than 32 levels"], Refused(deep(YamlArazzoReader.Deepest + 1)).Findings);
    }

    [Theory]
    [InlineData(YamlArazzoReader.Longest, true)]
    [InlineData(YamlArazzoReader.Longest + 1, false)]
    public void ReadsAnIdentifierOrAnAddressOfUpToThreeHundredCharactersAndALongerOneAsEmpty(int length, bool read)
    {
        var (url, workflowId, stepId) = (new string('u', length), new string('w', length), new string('s', length));
        var content = Valid(url, $"      - stepId: {stepId}\n        operationId: createOrder\n")
            .Replace("workflowId: place-and-pay", "workflowId: " + workflowId, StringComparison.Ordinal);

        var written = reader.Read(Document(content));

        var workflow = Assert.Single(written.Workflows);
        Assert.Equal(read ? (url, workflowId, stepId) : ("", "", ""), (written.Sources[0].Url, workflow.WorkflowId, workflow.Steps[0].StepId));
    }

    [Fact]
    public void RefusesADocumentThatIsNotYamlOrTooDeep()
    {
        Assert.NotEmpty(Refused("arazzo: [unclosed").Findings);
        Assert.NotEmpty(Refused(string.Concat(Enumerable.Repeat("a: ", 40)) + "b").Findings);
        Assert.Equal(["not a mapping"], Refused("- a list").Findings);
    }

    [Fact]
    public void RefusesAnAliasBombOfAFewHundredBytes()
    {
        var thirty = (string item) => "[" + string.Join(", ", Enumerable.Repeat(item, 30)) + "]";
        var bomb = "x-bomb:\n  l0: &a0 " + thirty("x") + "\n  l1: &a1 " + thirty("*a0") + "\n  l2: &a2 " + thirty("*a1") + "\n  l3: " + thirty("*a2") + "\n";

        Assert.True(bomb.Length < 1000);
        Assert.NotEmpty(Refused(bomb).Findings);
    }

    [Fact]
    public void RefusesADocumentThatFailsTheArazzoCheck()
    {
        var refusal = Refused("""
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
    public void EverySourceDescriptionIsReadPastTheTwentieth()
    {
        var extra = string.Concat(Enumerable.Range(1, 24).Select(index => $"  - name: api-{index}\n    url: ../api-{index}.yaml\n    type: openapi\n"));
        var content = Valid("../order-api-1.3.yaml", string.Empty).Replace("    type: openapi\n", "    type: openapi\n" + extra, StringComparison.Ordinal);

        var sources = reader.Read(Document(content)).Sources;

        Assert.Equal(25, sources.Count);
        Assert.Equal(new WrittenSource("api-24", "../api-24.yaml"), sources[^1]);
    }

    [Fact]
    public void AKeyWrittenTwiceIsRefused() =>
        Assert.NotEmpty(Refused(Valid("../order-api-1.3.yaml", string.Empty) + "workflows: []\n").Findings);

    [Fact]
    public void ADocumentIsRequired() => Assert.Throws<ArgumentNullException>("document", () => reader.Read(null!));

    private ArazzoNotReadableException Refused(string content) =>
        Assert.Throws<ArazzoNotReadableException>(() => reader.Read(Document(content)));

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
