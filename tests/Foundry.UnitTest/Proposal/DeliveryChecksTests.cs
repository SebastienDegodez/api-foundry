namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

/// <summary>Port of DeliveryChecksTest.java.</summary>
public sealed class DeliveryChecksTests
{
    private const string Examples = "examples/api-pastry-2.0.examples.yaml";
    private const string AiExamples = "examples/api-pastry-2.0.ai-examples.yaml";

    public static TheoryData<string, string> Secrets() => new()
    {
        { "-----BEGIN RSA PRIVATE KEY-----\nMIIE\n", "private-key" },
        { "-----BEGIN PRIVATE KEY-----\n", "private-key" },
        { "token: ghp_" + new string('a', 36), "github-token" },
        { "token: gho_" + string.Concat(Enumerable.Repeat("B1", 18)), "github-token" },
        { "x-api-key: AKIAIOSFODNN7EXAMPLE", "aws-access-key" },
        { "x-api-key: ASIAIOSFODNN7EXAMPLE", "aws-access-key" },
        { "hook: xoxb-1234567890-abc", "slack-token" },
        { "token: github_pat_11ABCDEFG0123456789_abcdefghijklmnopqrstuvwxyz", "github-token" },
        { "token: eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJjbGFpcmUifQ.c2lnbmF0dXJlLXZhbHVl", "json-web-token" },
        { "key: sk_" + "live_4eC39HqLyjWDarjtT1zdp7dc", "stripe-key" },
        { "key: rk_" + "live_4eC39HqLyjWDarjtT1zdp7dc", "stripe-key" },
        { "key: AIzaSyA1b2C3d4E5f6G7h8I9j0K1l2M3n4O5p6Q", "google-api-key" },
    };

    public static TheoryData<string, string> CredentialsInExamples() => new()
    {
        { "password: aaaaaaaa", "password" },
        { "{\"login\":\"claire\",\"password\":\"P@ssw0rd!\"}", "password" },
        { "\"password\": \"S3cr3t!Pa55\"", "password" },
        { "user_pwd: hunter2", "password" },
        { "newPassword: hunter2", "password" },
        { "db.password=hunter2", "password" },
        { "OAUTH_CLIENT_SECRET: " + "9f86d081884c7d659a2feaa0c55ad015", "client-secret" },
        { "Authorization: Bearer abc123", "authorization" },
        { "headers:\n  Authorization: Basic Y2xhaXJlOnMzY3IzdA==", "authorization" },
        { "client_secret: " + "9f86d081884c7d659a2feaa0c55ad015", "client-secret" },
        { "x-api-key: " + "a3f1c2e4b5d6978812345678abcdef90", "api-key" },
    };

    public static TheoryData<string> LookAlikes() =>
    [
        "-----BEGIN PUBLIC KEY-----", "ghp_" + new string('a', 35), "token: xghp_" + new string('a', 36),
        "AKIAIOSFODNN7EXAMPL", "AKIAIOSFODNN7EXAMPLEX", "akiaiosfodnn7example", "xoxb-123456789",
        "name: Millefeuille", "password: <your-password>", "password: ${PASSWORD}", "password: '{{password}}'",
        "password: \"********\"", "password:", "password:\n  type: string", "authorization:\n  description: who",
        "Authorization: Bearer {{token}}", "Authorization: <token>", "Authorization: Bearer ${TOKEN}",
        "sk_" + "test_4eC39HqLyjWDarjtT1zdp7dc", "eyJhbGciOiJIUzI1NiJ9", "\"requirePassword\": true",
        "showPassword: false", "mustChangePwd=TRUE", "resetPassword: null",
    ];

    [Fact]
    public void ARealTokenInAnAuthorizationHeaderStillFails()
    {
        CheckResult noSecret = ContentChecks.Of(Delivered(new ProposedFile(Examples,
            "Authorization: Bearer eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJjbGFpcmUifQ.c2lnbmF0dXJlLXZhbHVl")))[0];
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, Examples, "json-web-token"),
            new CheckFinding(FindingReason.SecretSuspected, Examples, "authorization")], noSecret.Findings);
        Assert.Equal(CheckOutcome.Failed, noSecret.Outcome());
    }

    [Theory]
    [MemberData(nameof(CredentialsInExamples))]
    public void ACredentialInAnExamplesFileIsFlaggedWithoutBlocking(string text, string kind)
    {
        CheckResult noSecret = ContentChecks.Of(Delivered(new ProposedFile(Examples, text)))[0];
        Assert.Equal([new CheckFinding(FindingReason.SecretSuspected, Examples, kind)], noSecret.Findings);
        Assert.Equal(CheckOutcome.Flagged, noSecret.Outcome());
    }

    [Theory]
    [MemberData(nameof(CredentialsInExamples))]
    public void ACredentialInThePullRequestTextFails(string text, string kind)
    {
        CheckResult noSecret = ContentChecks.Of(new DeliveryContent(Content(), new PullRequestText("foundry: examples", text)))[0];
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, "pull-request/body", kind)], noSecret.Findings);
        Assert.Equal(CheckOutcome.Failed, noSecret.Outcome());
    }

    [Fact]
    public void AClientSecretOrApiKeyThatIsNoLongHexValueIsNoFinding()
    {
        CheckResult noSecret = ContentChecks
            .Of(Delivered(new ProposedFile(Examples, "client_secret: my-client\nx-api-key: 1234")))[0];
        Assert.Empty(noSecret.Findings);
    }

    [Theory]
    [MemberData(nameof(Secrets))]
    public void FindsEachKindOfSecret(string text, string kind)
    {
        CheckResult noSecret = ContentChecks.Of(Delivered(new ProposedFile(Examples, text)))[0];
        Assert.Equal(DeliveryCheck.NoSecret, noSecret.Check);
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, Examples, kind)], noSecret.Findings);
        Assert.Equal(CheckOutcome.Failed, noSecret.Outcome());
    }

    [Theory]
    [MemberData(nameof(LookAlikes))]
    public void ATextThatOnlyLooksLikeASecretPasses(string text)
    {
        CheckResult noSecret = ContentChecks.Of(Delivered(new ProposedFile(Examples, text)))[0];
        Assert.Empty(noSecret.Findings);
        Assert.Equal(CheckOutcome.Passed, noSecret.Outcome());
    }

    [Fact]
    public void NamesEverySecretOfEveryFile()
    {
        ValueList<CheckFinding> findings = ContentChecks.Of(Delivered(new ProposedFile(Examples, "AKIAIOSFODNN7EXAMPLE"),
            new ProposedFile(AiExamples, "-----BEGIN EC PRIVATE KEY----- xoxp-1234567890")))[0].Findings;
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, Examples, "aws-access-key"),
            new CheckFinding(FindingReason.SecretFound, AiExamples, "private-key"),
            new CheckFinding(FindingReason.SecretFound, AiExamples, "slack-token")], findings);
    }

    [Fact]
    public void FlagsAnAiFileThatCarriesItsMentionWithoutFailing()
    {
        CheckResult aiFile = ContentChecks.Of(Delivered(new ProposedFile(Examples, "kind: APIExamples"),
            new ProposedFile(AiExamples, "# Generated by AI, review needed\nkind: APIExamples")))[1];
        Assert.Equal(DeliveryCheck.AiFileFlagged, aiFile.Check);
        Assert.Equal([new CheckFinding(FindingReason.AiFile, AiExamples, "")], aiFile.Findings);
        Assert.Equal(CheckOutcome.Flagged, aiFile.Outcome());
    }

    [Fact]
    public void FailsAnAiFileWhoseMentionIsNotInItsHeader()
    {
        CheckResult aiFile = ContentChecks.Of(Delivered(
            new ProposedFile(AiExamples, "kind: APIExamples\nmetadata:\n  name: Generated by AI, review needed\n")))[1];
        Assert.Equal(CheckOutcome.Failed, aiFile.Outcome());
    }

    [Fact]
    public void FlagsAnAiFileWrittenAsYml()
    {
        CheckResult aiFile = ContentChecks
            .Of(Delivered(new ProposedFile("examples/api-pastry-2.0.ai-examples.yml", "kind: APIExamples")))[1];
        Assert.Equal(CheckOutcome.Failed, aiFile.Outcome());
    }

    [Fact]
    public void FailsAnAiFileWithoutItsMention()
    {
        CheckResult aiFile = ContentChecks
            .Of(Delivered(new ProposedFile(AiExamples, "# Generated by AI\nkind: APIExamples")))[1];
        Assert.Equal([new CheckFinding(FindingReason.AiMentionMissing, AiExamples, "Generated by AI, review needed")],
            aiFile.Findings);
        Assert.Equal(CheckOutcome.Failed, aiFile.Outcome());
    }

    [Fact]
    public void AFileWrittenByAnAlgorithmIsNoAiFile()
    {
        CheckResult aiFile = ContentChecks.Of(Delivered(new ProposedFile(Examples, "kind: APIExamples")))[1];
        Assert.Equal(CheckOutcome.Passed, aiFile.Outcome());
    }

    [Fact]
    public void ACandidateReportsTheFormatResultsThenItsOwnChecks()
    {
        DeliveryCandidate candidate = new(Delivered(new ProposedFile(Examples, "AKIAIOSFODNN7EXAMPLE")), null);
        CheckResult openApi = new(DeliveryCheck.OpenapiValid, [new CheckFinding(FindingReason.ContractMissing, "", "")]);
        CheckReport report = candidate.Report([openApi, CheckResult.Passed(DeliveryCheck.ApiExamplesValid),
            CheckResult.Passed(DeliveryCheck.OperationKeysConform), CheckResult.Passed(DeliveryCheck.ArazzoValid)]);
        Assert.Equal([DeliveryCheck.OpenapiValid, DeliveryCheck.NoSecret], report.Failed().Select(result => result.Check).ToList());
        Assert.False(report.Deliverable());
        Assert.Equal(candidate.Proposed().Files(), candidate.Files());
    }

    [Fact]
    public void AReportNamesEveryCheckOnceInCatalogueOrder()
    {
        List<CheckResult> passed = [.. Enum.GetValues<DeliveryCheck>().Select(CheckResult.Passed)];
        List<CheckResult> reversed = [.. passed];
        reversed.Reverse();
        DeliveryCandidate candidate = Candidate();
        Assert.Throws<ArgumentException>(() => new CheckReport(candidate, new CheckResults(passed.Take(4).ToList())));
        Assert.Throws<ArgumentException>(() => new CheckReport(candidate, new CheckResults(reversed)));
        Assert.True(new CheckReport(candidate, new CheckResults(passed)).Deliverable());
        Assert.Empty(new CheckReport(candidate, new CheckResults(passed)).Failed());
    }

    [Fact]
    public void AFlagDoesNotBlockTheDelivery()
    {
        DeliveryCandidate candidate = Candidate();
        CheckReport report = Report(candidate, new CheckResult(DeliveryCheck.AiFileFlagged,
            [new CheckFinding(FindingReason.AiFile, AiExamples, "")]));
        Assert.True(report.Deliverable());
        report.RequireDeliverable(candidate);
    }

    [Fact]
    public void AFailedCheckBlocksTheDeliveryAndIsNamed()
    {
        CheckResult unknownProperty = new(DeliveryCheck.ApiExamplesValid,
            [new CheckFinding(FindingReason.AiFile, Examples, ""), new CheckFinding(FindingReason.UnknownProperty, Examples, "comment")]);
        DeliveryCandidate candidate = Candidate();
        DeliveryBlockedException blocked = Assert.Throws<DeliveryBlockedException>(
            () => Report(candidate, unknownProperty).RequireDeliverable(candidate));
        Assert.Equal([unknownProperty], blocked.Failed());
        Assert.Equal(CheckOutcome.Failed, unknownProperty.Outcome());
    }

    [Fact]
    public void AReportAnswersOnlyForTheCandidateItWasMadeFrom()
    {
        CheckReport report = Report(Candidate(), CheckResult.Passed(DeliveryCheck.NoSecret));
        DeliveryCandidate other = Candidate();
        Assert.Throws<ArgumentException>(() => report.RequireDeliverable(other));
    }

    [Fact]
    public void FindsASecretInThePullRequestText()
    {
        ValueList<CheckFinding> findings = ContentChecks
            .Of(new DeliveryContent(Content(),
                new PullRequestText("token ghp_" + new string('a', 36), "Authorization: Bearer 4f9c2a7e1b8d4c3f")))[0].Findings;
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, "pull-request/title", "github-token"),
            new CheckFinding(FindingReason.SecretFound, "pull-request/body", "authorization")], findings);
    }

    [Fact]
    public void APullRequestTextStaysWithinGitHubsLimits()
    {
        Assert.Equal(new string('t', 256), new PullRequestTitle(new string('t', 256)).Value);
        Assert.Equal(new string('b', 65_536), new PullRequestBody(new string('b', 65_536)).Value);
        Assert.Equal(256, Assert.Throws<PullRequestTitleInvalidException>(() => new PullRequestTitle(new string('t', 257))).Limit);
        Assert.Throws<PullRequestTitleInvalidException>(() => new PullRequestTitle("one\ntwo"));
        Assert.Throws<PullRequestTitleInvalidException>(() => new PullRequestTitle("one\rtwo"));
        Assert.Equal(65_536, Assert.Throws<PullRequestBodyTooLongException>(() => new PullRequestBody(new string('b', 65_537))).Limit);
    }

    [Fact]
    public void ReadsASeverityByItsName()
    {
        Assert.Equal(Severity.Breaking, Severities.Named("breaking"));
        Assert.Equal(Severity.Compatible, Severities.Named("compatible"));
        Assert.Throws<ArgumentException>(() => Severities.Named("BREAKING"));
        Assert.Throws<ArgumentException>(() => Severities.Named("minor"));
    }

    [Fact]
    public void APullRequestTextHasATitleAndAnEmptyBodyByDefault()
    {
        Assert.Equal("", new PullRequestText("foundry: examples", null!).Body.Value);
        Assert.Equal("body", new PullRequestText("foundry: examples", "body").Body.Value);
        Assert.Throws<PullRequestTitleMissingException>(() => new PullRequestText(null!, "body"));
        Assert.Throws<PullRequestTitleMissingException>(() => new PullRequestText("  ", "body"));
    }

    [Fact]
    public void AContractFoundryWroteIsReadWholeForSecretsAContractAPersonWroteIsNot()
    {
        SourceContract contract = new("orders-svc.openapi.yaml",
            "paths:\n  /orders:\n    get:\n      parameters:\n      - name: AKIAIOSFODNN7EXAMPLE\n");
        DeliveryCandidate candidate = new(Delivered(), contract);
        CheckReport report = Report(candidate, CheckResult.Passed(DeliveryCheck.NoSecret));
        Assert.Equal([new CheckFinding(FindingReason.SecretFound, "orders-svc.openapi.yaml", "aws-access-key")],
            report.ReadingItsContract().Results()[(int)DeliveryCheck.NoSecret].Findings);
        Assert.Empty(report.Results()[(int)DeliveryCheck.NoSecret].Findings);
        Assert.True(report.Deliverable());
        Assert.False(report.ReadingItsContract().Deliverable());
        Assert.Empty(Report(new DeliveryCandidate(Delivered(), null), CheckResult.Passed(DeliveryCheck.NoSecret))
            .ReadingItsContract().Failed());
    }

    [Fact]
    public void ASecretOfTheContractIsFoundByTheSecretCheckAlone()
    {
        SourceContract contract = new("orders-svc.openapi.yaml",
            "paths:\n  /orders:\n    get:\n      parameters:\n      - name: AKIAIOSFODNN7EXAMPLE\n");
        CheckReport report = Report(new DeliveryCandidate(Delivered(), contract), CheckResult.Passed(DeliveryCheck.NoSecret));
        Assert.All(report.ReadingItsContract().Results().Where(result => result.Check != DeliveryCheck.NoSecret),
            result => Assert.Empty(result.Findings));
    }

    [Fact]
    public void AContractFoundryWroteLeavesOnlyOnceNoCheckFailedOnItsWholeText()
    {
        DeliveryContent content = Delivered();
        DeliveryCandidate clean = new(content, new SourceContract("a.openapi.yaml", "openapi: 3.1.0\n"));
        DeliveryCandidate keyed = new(content, new SourceContract("a.openapi.yaml", "x: AKIAIOSFODNN7EXAMPLE\n"));
        Checks passing = new(candidate => Report(candidate, CheckResult.Passed(DeliveryCheck.NoSecret)));
        Assert.Equal(content, clean.CheckedWholeWith(passing));
        Assert.Equal(content, keyed.CheckedWith(passing));
        Assert.Throws<DeliveryBlockedException>(() => keyed.CheckedWholeWith(passing));
    }

    [Fact]
    public void CandidatesCheckedTogetherAreEachCheckedInOrder()
    {
        DeliveryCandidate first = Candidate();
        DeliveryCandidate second = Candidate();
        List<DeliveryCandidate> checkedCandidates = [];
#pragma warning disable CA1859 // the default method CheckEach is only reachable through the interface
        IDeliveryChecks recording = new Checks(candidate =>
        {
            checkedCandidates.Add(candidate);
            return Report(candidate, CheckResult.Passed(DeliveryCheck.NoSecret));
        });
#pragma warning restore CA1859
        IReadOnlyList<CheckReport> reports = recording.CheckEach([first, second]);
        Assert.Equal([first, second], checkedCandidates);
        Assert.Equal(2, reports.Count);
        Assert.All(reports, report => Assert.True(report.Deliverable()));
        Assert.Empty(recording.CheckEach([]));
    }

    private static CheckReport Report(DeliveryCandidate candidate, CheckResult result) =>
        new(candidate, new CheckResults([.. Enum.GetValues<DeliveryCheck>()
            .Select(check => check == result.Check ? result : CheckResult.Passed(check))]));

    private static DeliveryCandidate Candidate() => new(Delivered(), null);

    private static DeliveryContent Delivered(params ProposedFile[] files) =>
        new(Content(files), new PullRequestText("foundry: examples", ""));

    private static ProposedContent Content(params ProposedFile[] files) =>
        new(new ProposalSubject(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0")),
            new ProposedFiles(files), new CoverageReport([]));
}
