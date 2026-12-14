using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The checks of E1.10 on real files: the reference files of tests/Resources, one invalid file per check, each failing its
/// own check and only that check.
/// </summary>
public sealed class ParsedDeliveryChecksTests
{
    private const string ExamplesFile = "examples/api-pastry-2.0.examples.yaml";
    private const string AiFile = "examples/api-pastry-2.0.ai-examples.yaml";
    private const string ArazzoFile = "arazzo/payer-une-commande.arazzo.yaml";

    private static readonly ProposedFile ValidExamples = new(ExamplesFile, Reference("valid/api-pastry-2.0.examples.yaml"));
    private static readonly SourceContract Contract = new("api-pastry-2.0.yaml", Reference("api-pastry-2.0.yaml"));

    private readonly ParsedDeliveryChecks checks = new();

    public static TheoryData<string, string, string, DeliveryCheck, FindingReason, string> InvalidFiles() => new()
    {
        { "openapi-valid", ExamplesFile, Reference("valid/api-pastry-2.0.examples.yaml"), DeliveryCheck.OpenapiValid, FindingReason.OpenApiInvalid, "api-pastry-2.0.yaml" },
        { "api-examples-v1alpha1", ExamplesFile, Reference("api-examples-v1alpha1/api-pastry-2.0.examples.yaml"), DeliveryCheck.ApiExamplesValid, FindingReason.UnknownProperty, ExamplesFile },
        { "operation-keys", ExamplesFile, Reference("operation-keys/api-pastry-2.0.examples.yaml"), DeliveryCheck.OperationKeysConform, FindingReason.UnknownOperation, ExamplesFile },
        { "no-secret", ExamplesFile, Reference("no-secret/api-pastry-2.0.examples.yaml"), DeliveryCheck.NoSecret, FindingReason.SecretFound, ExamplesFile },
        { "ai-file-flagged", AiFile, Reference("ai-file-flagged/api-pastry-2.0.ai-examples.yaml"), DeliveryCheck.AiFileFlagged, FindingReason.AiMentionMissing, AiFile },
    };

    public static TheoryData<string, string, string, FindingReason> UnreadableExamples() => new()
    {
        { "an empty file", ExamplesFile, "", FindingReason.SchemaViolation },
        { "a file that is only a word", ExamplesFile, "hello\n", FindingReason.SchemaViolation },
        { "a list at the root", ExamplesFile, "- apiVersion: mocks.microcks.io/v1alpha1\n", FindingReason.SchemaViolation },
        { "a .yml file with an unknown root property", "examples/api-pastry-2.0.examples.yml", "comment: relu\n" + Reference("valid/api-pastry-2.0.examples.yaml"), FindingReason.UnknownProperty },
        { "a root key written twice", ExamplesFile, Reference("valid/api-pastry-2.0.examples.yaml") + "kind: APIExamples\n", FindingReason.SchemaViolation },
        { "a second document", ExamplesFile, Reference("valid/api-pastry-2.0.examples.yaml") + "---\nkind: APIExamples\n", FindingReason.SchemaViolation },
        { "a file no check knows", "examples/notes.txt", "kind: APIExamples\n", FindingReason.UnrecognisedFile },
    };

    /// <summary>A text the examples check cannot read, and the finding that tells its author why.</summary>
    public static TheoryData<string, string> UnreadableTexts() => new()
    {
        { "", "/ : the file is empty" },
        { "? [a]\n: v\n", "/ : a key is not a scalar" },
        { "x: " + new string('[', ReadingLimits.Depth + 1) + new string(']', ReadingLimits.Depth + 1) + "\n", "/ : the document is too large or too deeply nested" },
    };

    [Fact]
    public void TheGeneratedFilesOfApiPastryPassEveryCheck()
    {
        var report = checks.Check(Candidate([ValidExamples], Contract));

        Assert.Equal(Enum.GetValues<DeliveryCheck>().Select(CheckResult.Passed), report.Results());
    }

    [Theory]
    [MemberData(nameof(InvalidFiles))]
    public void EachReferenceInvalidFileFailsItsOwnCheckOnly(string dataset, string path, string content, DeliveryCheck check, FindingReason reason, string failingPath)
    {
        var contract = dataset == "openapi-valid" ? new SourceContract("api-pastry-2.0.yaml", Reference("openapi-valid/api-pastry-2.0.yaml")) : Contract;
        ProposedFile[] examples = dataset switch
        {
            "openapi-valid" => [ValidExamples],
            "ai-file-flagged" => [ValidExamples, new ProposedFile(path, content)],
            _ => [new ProposedFile(path, content)],
        };

        var report = checks.Check(Candidate(examples, contract));

        Assert.Equal([check], report.Failed().Select(result => result.Check));
        var findings = report.Failed()[0].Findings;
        Assert.Equal([reason], findings.Select(finding => finding.Reason).Distinct());
        Assert.Equal([failingPath], findings.Select(finding => finding.Path()).Distinct());
    }

    [Fact]
    public void NamesTheUnknownRootPropertyAndTheUnknownOperation()
    {
        var unknownProperty = checks.Check(Candidate([new ProposedFile(ExamplesFile, Reference("api-examples-v1alpha1/api-pastry-2.0.examples.yaml"))], Contract));
        var unknownOperation = checks.Check(Candidate([new ProposedFile(ExamplesFile, Reference("operation-keys/api-pastry-2.0.examples.yaml"))], Contract));

        Assert.Equal([new CheckFinding(FindingReason.UnknownProperty, ExamplesFile, "comment")], unknownProperty.Failed()[0].Findings);
        Assert.Equal([new CheckFinding(FindingReason.UnknownOperation, ExamplesFile, "DELETE /pastry/{name}")], unknownOperation.Failed()[0].Findings);
    }

    [Fact]
    public void NamesAnUnknownPropertyInsideAnExample()
    {
        var examples = Reference("valid/api-pastry-2.0.examples.yaml").Replace("      request: {}\n", "      request: {}\n      comment: relu\n", StringComparison.Ordinal);

        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, examples)], Contract));

        Assert.Equal([DeliveryCheck.ApiExamplesValid], report.Failed().Select(result => result.Check));
        Assert.Equal([new CheckFinding(FindingReason.UnknownProperty, ExamplesFile, "comment")], report.Failed()[0].Findings);
    }

    [Fact]
    public void ExplainsAViolationInsideAnExampleByTheClosestAlternative()
    {
        var examples = Reference("valid/api-pastry-2.0.examples.yaml").Replace("      request: {}\n", "      request: none\n", StringComparison.Ordinal);

        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, examples)], Contract));

        var finding = Assert.Single(report.Failed()[0].Findings);
        Assert.Equal(FindingReason.SchemaViolation, finding.Reason);
        Assert.StartsWith("/operations/GET ~1pastry/nominal/request : ", finding.Detail(), StringComparison.Ordinal);
    }

    [Fact]
    public void CandidatesCheckedTogetherGetTheReportsEachGetsAlone()
    {
        var invalid = new SourceContract("api-pastry-2.0.yaml", "just: text\n");
        IReadOnlyList<DeliveryCandidate> candidates =
        [
            Candidate([ValidExamples], Contract), Candidate([ValidExamples], Contract), Candidate([ValidExamples], invalid),
            Candidate([ValidExamples], Contract), Candidate([ValidExamples], null),
        ];

        var together = checks.CheckEach(candidates);

        Assert.Equal(candidates.Select(candidate => checks.Check(candidate).Failed()), together.Select(report => report.Failed()));
        Assert.Equal(
            [[], [], [DeliveryCheck.OpenapiValid, DeliveryCheck.OperationKeysConform], []],
            together.Take(4).Select(report => report.Failed().Select(result => result.Check).Distinct().ToList()));
    }

    [Fact]
    public async Task TheAsyncTwinsGiveTheReportsOfTheSynchronousChecks()
    {
        var token = TestContext.Current.CancellationToken;
        var invalid = new SourceContract("api-pastry-2.0.yaml", "just: text\n");
        IReadOnlyList<DeliveryCandidate> candidates =
            [Candidate([ValidExamples], Contract), Candidate([ValidExamples], invalid), Candidate([ValidExamples], null)];

        var each = await checks.CheckEachAsync(candidates, token);
        var alone = await checks.CheckAsync(candidates[1], token);

        Assert.Equal(checks.CheckEach(candidates).Select(report => report.Failed()), each.Select(report => report.Failed()));
        Assert.Equal(checks.Check(candidates[1]).Failed(), alone.Failed());
        Assert.NotEmpty(alone.Failed());
    }

    [Fact]
    public async Task TheAsyncTwinsStopWhenTheCallerCancelled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var candidate = Candidate([ValidExamples], Contract);

        await Assert.ThrowsAsync<OperationCanceledException>(() => checks.CheckAsync(candidate, cancelled.Token).AsTask());
        await Assert.ThrowsAsync<OperationCanceledException>(() => checks.CheckEachAsync([candidate], cancelled.Token).AsTask());
    }

    [Fact]
    public void AContractWithAnExternalReferenceIsInvalid()
    {
        var report = checks.Check(Candidate([ValidExamples], new SourceContract("api-pastry-2.0.yaml",
            "openapi: 3.0.3\ninfo: {title: t, version: '1'}\npaths:\n  /x: {$ref: 'http://127.0.0.1:9/x'}\n")));

        Assert.Contains(DeliveryCheck.OpenapiValid, report.Failed().Select(result => result.Check));
    }

    [Fact]
    public void AContractThatIsNoOpenApiDocumentIsInvalid()
    {
        var report = checks.Check(Candidate([ValidExamples], new SourceContract("api-pastry-2.0.yaml", "just: text\n")));

        Assert.Equal(DeliveryCheck.OpenapiValid, report.Failed()[0].Check);
        Assert.Equal(FindingReason.OpenApiInvalid, report.Failed()[0].Findings[0].Reason);
    }

    [Fact]
    public void WithoutContractTheContractChecksFail()
    {
        var report = checks.Check(Candidate([ValidExamples], null));

        Assert.Equal([DeliveryCheck.OpenapiValid, DeliveryCheck.OperationKeysConform], report.Failed().Select(result => result.Check));
        Assert.All(report.Failed().SelectMany(result => result.Findings), finding => Assert.Equal(FindingReason.ContractMissing, finding.Reason));
    }

    [Fact]
    public void AnUnreadableExamplesFileViolatesTheSchema()
    {
        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, "operations: [unclosed\n")], Contract));

        Assert.Equal(CheckOutcome.Failed, report.Results()[1].Outcome());
        Assert.Equal(FindingReason.SchemaViolation, report.Results()[1].Findings[0].Reason);
    }

    [Theory]
    [MemberData(nameof(UnreadableTexts))]
    public void AnUnreadableExamplesFileSaysWhyInItsFinding(string content, string detail)
    {
        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, content)], Contract));

        Assert.Equal(detail, report.Results()[1].Findings[0].Detail());
    }

    [Theory]
    [MemberData(nameof(UnreadableExamples))]
    public void AFileTheChecksCannotReadAsApiExamplesFails(string name, string path, string content, FindingReason reason)
    {
        Assert.NotEmpty(name);

        var report = checks.Check(Candidate([ValidExamples, new ProposedFile(path, content)], Contract));

        Assert.Equal([DeliveryCheck.ApiExamplesValid], report.Failed().Select(result => result.Check));
        Assert.Equal([reason], report.Failed()[0].Findings.Select(finding => finding.Reason).Distinct());
        Assert.Equal([path], report.Failed()[0].Findings.Select(finding => finding.Path()).Distinct());
    }

    [Fact]
    public void TheReferenceWorkflowPasses()
    {
        var result = ArazzoSchemaCheck.Check(Arazzo(ReferenceWorkflow()));

        Assert.Equal(CheckResult.Passed(DeliveryCheck.ArazzoValid), result);
    }

    [Fact]
    public void ADeliveryWithoutArazzoFilePasses()
    {
        var result = ArazzoSchemaCheck.Check(new ProposedFiles([new ProposedFile("examples/a.examples.yaml", "kind: APIExamples")]));

        Assert.Equal(CheckOutcome.Passed, result.Outcome());
    }

    [Fact]
    public void AnArazzoDocumentTheSchemaRefusesFails()
    {
        var noInfo = ReferenceWorkflow()
            .Replace("info:\n  title: Payer une commande\n  version: 1.0.0\n", "", StringComparison.Ordinal)
            .Replace("arazzo: 1.1.0", "arazzo: 2.0.0", StringComparison.Ordinal);

        var findings = ArazzoSchemaCheck.Check(Arazzo(noInfo)).Findings;

        Assert.All(findings, finding => Assert.True(finding.Reason == FindingReason.SchemaViolation && finding.Path() == ArazzoFile, finding.ToString()));
        Assert.Contains(findings, finding => finding.Detail().Contains("info", StringComparison.Ordinal));
        Assert.Contains(findings, finding => finding.Detail().StartsWith("/arazzo", StringComparison.Ordinal));
    }

    [Fact]
    public void AnArazzoStepOutputNoEarlierStepDeclaresIsRefused()
    {
        var misspelt = ReferenceWorkflow().Replace("$steps.", "$steps.unknown-", StringComparison.Ordinal);
        Assert.NotEqual(ReferenceWorkflow(), misspelt);

        var findings = ArazzoSchemaCheck.Check(Arazzo(misspelt)).Findings;

        Assert.Contains(findings, finding => finding.Detail().Contains("names no output of an earlier step", StringComparison.Ordinal));
    }

    [Fact]
    public void AnArazzoFileThatIsNoYamlMappingFails()
    {
        var findings = ArazzoSchemaCheck.Check(Arazzo("- just\n- a list\n")).Findings;

        Assert.Equal([new CheckFinding(FindingReason.SchemaViolation, ArazzoFile, "/ : not a mapping")], findings);
    }

    [Fact]
    public void ADocumentThatExpandsPastTheBudgetIsRefusedForItsSize()
    {
        var laughs = "a: &a [x, x, x, x, x, x, x, x, x, x]\n"
            + string.Concat(Enumerable.Range(0, 8).Select(level => $"b{level}: &b{level} [{string.Join(", ", Enumerable.Repeat(level == 0 ? "*a" : $"*b{level - 1}", 10))}]\n"));

        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, laughs)], Contract));

        Assert.Contains("too many nodes", report.Results()[1].Findings[0].Detail(), StringComparison.Ordinal);
    }

    [Fact]
    public void AnAnchorThatContainsItselfIsRefusedNotAStackOverflow()
    {
        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, "a: &a [*a]\n")], Contract));

        Assert.Contains("nested too deeply", report.Results()[1].Findings[0].Detail(), StringComparison.Ordinal);
        Assert.Equal(FindingReason.SchemaViolation, report.Results()[1].Findings[0].Reason);
    }

    [Fact]
    public void AMappingThatContainsItselfThroughAnAliasIsRefused()
    {
        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, "a: &a\n  b: *a\n")], Contract));

        Assert.Contains("nested too deeply", report.Results()[1].Findings[0].Detail(), StringComparison.Ordinal);
    }

    [Fact]
    public void ADeepChainOfAliasesIsRefusedNotWalked()
    {
        var chain = "l0: &l0 [x]\n" + string.Concat(Enumerable.Range(1, 150).Select(level => $"l{level}: &l{level} [*l{level - 1}]\n"));

        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, chain)], Contract));

        Assert.Contains("nested too deeply", report.Results()[1].Findings[0].Detail(), StringComparison.Ordinal);
    }

    [Fact]
    public void ADocumentNestedSeventyDeepGivesAFindingNotAnException()
    {
        var deep = string.Concat(Enumerable.Range(0, 70).Select(level => new string(' ', level * 2) + "k:\n")) + new string(' ', 140) + "v: 1\n";

        var report = checks.Check(Candidate([new ProposedFile(ExamplesFile, "apiVersion: mocks.microcks.io/v1alpha1\nx:\n" + string.Join("\n", deep.Split('\n').Select(line => "  " + line)))], Contract));

        Assert.NotEmpty(report.Results()[1].Findings);
    }

    [Fact]
    public void AContractThatThrowsWhileBeingReadIsInvalidNotAnException()
    {
        var report = checks.Check(Candidate([ValidExamples], new SourceContract("api-pastry-2.0.yaml", "openapi: 3.0.3\ninfo: [unclosed\n")));

        Assert.Equal(FindingReason.OpenApiInvalid, report.Failed()[0].Findings[0].Reason);
    }

    private static ProposedFiles Arazzo(string content) => new([new ProposedFile(ArazzoFile, content)]);

    private static string ReferenceWorkflow() => Reference("../arazzo-order-flow/payer-une-commande.arazzo.yaml");

    private static DeliveryCandidate Candidate(IEnumerable<ProposedFile> files, SourceContract? contract) =>
        new(new DeliveryContent(
                new ProposedContent(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")), new ProposedFiles(files), new CoverageReport([])),
                new PullRequestText("title", "")),
            contract);

    private static string Reference(string relative) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ProposalAdapters", "reference", "delivery-checks", relative));
}
