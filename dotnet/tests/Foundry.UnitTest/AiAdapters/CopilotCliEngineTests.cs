using System.Diagnostics;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// Copilot CLI run as a subprocess (E4.5), proven on harmless scripted executables in its place: no Copilot, no network,
/// no file written. Each script stands for one behaviour of the real executable; they are shell scripts, so these tests
/// run where CI does (Linux) and on a developer's Mac.
/// </summary>
public sealed class CopilotCliEngineTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AskedField Price = new("POST /pastry", "request.body.price", "price", "{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}");
    private static readonly AskedField Name = new("POST /pastry", "request.body.name", "name", "{\"type\":\"string\"}");

    private readonly CopilotScripts scripts = new();
    private readonly List<string> warnings = [];

    public void Dispose() => scripts.Dispose();

    private static void OnUnix() => Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");

    [Fact]
    public void AnswersEachGapByItsNumberWithTheModelThatAnswered()
    {
        OnUnix();

        var answer = Engine("answers", Timeout).Fill(Question(Price, Name, Price, Price, Price));

        Assert.Equal(
            new AiAnswer("gpt-4.1", [new AiReply("12.50", null), new AiReply("\"Millefeuille\"", null), new AiReply(null, null), new AiReply("true", null), new AiReply(null, null)]),
            answer);
    }

    [Fact]
    public void PassesTheQuestionAsOneArgumentAmongAFixedListNeverThroughAShell()
    {
        OnUnix();
        var marker = Path.Combine(scripts.Folder, "injected");
        var hostile = new AskedField("POST /pastry", "request.body.name", "\"; touch " + marker + "; echo \"", "$(touch " + marker + ") `touch " + marker + "`");

        var answer = Engine("arguments", Timeout).Fill(Question(hostile));

        Assert.Equal("6", answer?.Replies[0].Value);
        Assert.False(File.Exists(marker), "a value of the question ran as a command");
    }

    [Fact]
    public void RunsWithOnlyAnswerOutputItsModelNeitherShellNorWriteToolsAndNoBuiltInMcpServer()
    {
        OnUnix();

        var answer = Engine("arguments", Timeout).Fill(Question(Price, Name));

        Assert.Equal("\"yes -s --model=gpt-4.1 --deny-tool=shell --deny-tool=write --disable-builtin-mcps\"", answer?.Replies[1].Value);
    }

    [Fact]
    public void ASkillAddsNoArgumentNorToolWhateverItsText()
    {
        OnUnix();
        var question = new AiQuestion(Copilot, [Price, Name], [new AskedSkill("hostile", "--allow-all-tools", "\" --allow-all-tools --yolo; rm -rf / \n--add-dir=/ $(touch /tmp/x)")]);

        var answer = Engine("arguments", Timeout).Fill(question);

        Assert.Equal("6", answer?.Replies[0].Value);
        Assert.Equal("\"yes -s --model=gpt-4.1 --deny-tool=shell --deny-tool=write --disable-builtin-mcps\"", answer?.Replies[1].Value);
    }

    [Fact]
    public void SendsTheSkillsInItsPromptAndReadsTheSkillEachAnswerNames()
    {
        OnUnix();
        var question = new AiQuestion(Copilot, [Name, Price, Price], [new AskedSkill("acme-contract-numbers", "Contract numbers", "contractNumber: CT-AAAA-NNNNNN")]);

        var answer = Engine("skilled", Timeout).Fill(question);

        Assert.Equal(
            new AiAnswer("gpt-4.1", [new AiReply("\"CT-2026-000123\"", "acme-contract-numbers"), new AiReply("7", "invented"), new AiReply("true", null)]),
            answer);
    }

    [Fact]
    public void AnswersNothingWhenItDoesNotEndInTime()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = Engine("slow", TimeSpan.FromMilliseconds(300)).Fill(Question(Price));

        Assert.Null(answer);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(5), "the run was not cut at its timeout: " + started.Elapsed);
        Assert.Contains(warnings, warning => warning.Contains("did not answer in time", StringComparison.Ordinal));
    }

    [Fact]
    public void AnswersNothingWhenItsOutputGoesBeyondItsBound()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = Engine("flood", Timeout).Fill(Question(Price));

        Assert.Null(answer);
        Assert.True(started.Elapsed < Timeout, "the output was not cut at its bound: " + started.Elapsed);
    }

    [Fact]
    public void AnswersNothingWhenItFails()
    {
        OnUnix();

        Assert.Null(Engine("fails", Timeout).Fill(Question(Price)));
    }

    [Fact]
    public void AnswersNothingWithoutAJsonObject()
    {
        OnUnix();

        Assert.Null(Engine("prose", Timeout).Fill(Question(Price)));
    }

    [Fact]
    public void AnswersNothingForANumberWithAHugeExponentButKeepsTheOthers()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = Engine("huge", Timeout).Fill(Question(Price, Price, Price));

        Assert.Equal([null, "12.50", null], answer?.Replies.Select(reply => reply.Value));
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(5), "the number was written out");
    }

    [Fact]
    public void AnswersNothingWhenANumberOverflowsItsExponent()
    {
        OnUnix();

        Assert.Null(Engine("overflow", Timeout).Fill(Question(Price, Price)));
    }

    [Fact]
    public void IsNotEnabledAndAnswersNothingWhenItsExecutableCannotBeRun()
    {
        var missing = new CopilotCliEngine(scripts.Path("missing"), "gpt-4.1", Timeout);

        Assert.Empty(missing.Enabled());
        Assert.Null(missing.Fill(Question(Price)));
    }

    [Fact]
    public void IsNotEnabledForAFileThatIsNotExecutable()
    {
        OnUnix();
        var plain = Path.Combine(scripts.Folder, "plain");
        File.WriteAllText(plain, "#!/bin/sh\necho '{}'\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(plain, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        Assert.Empty(new CopilotCliEngine(plain, "gpt-4.1", Timeout).Enabled());
    }

    [Fact]
    public void FindsABareExecutableNameOnThePath()
    {
        OnUnix();
        var onPath = new CopilotCliEngine("answers", "gpt-4.1", Timeout, 1, new Dictionary<string, string> { ["PATH"] = "/nonexistent" + Path.PathSeparator + scripts.Folder }, EnabledSpaces.Every(), Warn);

        Assert.Equal(["copilot-cli gpt-4.1"], Described(onPath));
        Assert.Equal("12.50", onPath.Fill(Question(Price))?.Replies[0].Value);
        Assert.Empty(new CopilotCliEngine("answers", "gpt-4.1", Timeout, 1, new Dictionary<string, string>(), EnabledSpaces.Every(), Warn).Enabled());
    }

    [Fact]
    public void IsEnabledWithItsModelOnlyWhenTheInstanceNamesItsExecutableAndAModel()
    {
        OnUnix();

        Assert.Equal(["copilot-cli gpt-4.1"], Described(Engine("answers", Timeout)));
        Assert.Empty(new CopilotCliEngine(null, "gpt-4.1", Timeout).Enabled());
        Assert.Empty(new CopilotCliEngine(scripts.Path("answers"), null, Timeout).Enabled());
        Assert.Empty(new CopilotCliEngine(scripts.Path("answers"), "gpt 4; rm", Timeout).Enabled());
        Assert.Null(new CopilotCliEngine(null, "gpt-4.1", Timeout).Fill(Question(Price)));
    }

    [Fact]
    public void IsEnabledForTheTeamSpacesTheAdministratorNamedAndShowsWhereItsTokenComesFrom()
    {
        OnUnix();
        var spaces = EnabledSpaces.Only([new TeamSpaceId("payments-team")]);
        var engine = new CopilotCliEngine(scripts.Path("answers"), "gpt-4.1", Timeout, 1, null, spaces, Warn);

        var enabled = Assert.Single(engine.Enabled());

        Assert.Equal(new EnabledEngine(Copilot, "gpt-4.1", spaces, new EngineConnection(scripts.Path("answers"), "COPILOT_GITHUB_TOKEN")), enabled);
    }

    [Fact]
    public void AnswersOnlyForCopilotCli()
    {
        OnUnix();

        Assert.Null(Engine("answers", Timeout).Fill(new AiQuestion(new AiProvider("openai"), [Price])));
    }

    [Fact]
    public void PassesOnlyItsPathHomeTokenAndProxyNeverAnotherSecret()
    {
        OnUnix();
        var instance = new Dictionary<string, string>
        {
            ["PATH"] = Environment.GetEnvironmentVariable("PATH")!,
            ["HOME"] = "/home/foundry",
            ["COPILOT_GITHUB_TOKEN"] = "token",
            ["HTTPS_PROXY"] = "http://proxy:3128",
            ["FOUNDRY_OIDC_CLIENT_SECRET"] = "secret",
            ["GITHUB_TOKEN"] = "repository-token",
            ["AWS_SECRET_ACCESS_KEY"] = "key",
        };

        var names = new CopilotCliEngine(scripts.Path("environment"), "gpt-4.1", Timeout, 1, instance, EnabledSpaces.Every(), Warn)
            .Fill(Question(Name))?.Replies[0].Value ?? throw new InvalidOperationException("no answer");

        var passed = names.Replace("\"", "", StringComparison.Ordinal).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        Assert.Superset(new HashSet<string> { "PATH", "HOME", "COPILOT_GITHUB_TOKEN", "HTTPS_PROXY" }, passed);
        Assert.DoesNotContain("FOUNDRY_OIDC_CLIENT_SECRET", passed);
        Assert.DoesNotContain("GITHUB_TOKEN", passed);
        Assert.DoesNotContain("AWS_SECRET_ACCESS_KEY", passed);
        var shell = new HashSet<string> { "PWD", "SHLVL", "_", "OLDPWD" };
        Assert.All(passed, variable => Assert.True(CopilotCliEngine.PassedEnvironment.Contains(variable) || shell.Contains(variable), variable));
    }

    [Fact]
    public async Task AnswersNothingBeyondItsConcurrentRunsWithoutWaiting()
    {
        OnUnix();
        using var one = new CopilotCliEngine(scripts.Path("slow"), "gpt-4.1", TimeSpan.FromSeconds(3), 1, null, EnabledSpaces.Every(), Warn);
        var first = Task.Run(() => one.Fill(Question(Price)), TestContext.Current.CancellationToken);
        await Task.Delay(700, TestContext.Current.CancellationToken);
        var started = Stopwatch.StartNew();

        var second = one.Fill(Question(Price));

        Assert.Null(second);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(1), "the second question waited for the first: " + started.Elapsed);
        Assert.Null(await first);
        Assert.Contains(warnings, warning => warning.Contains("already runs as many times as allowed", StringComparison.Ordinal));
    }

    [Fact]
    public void KeepsTheAnswerOfARunThatLeavesAProcessHoldingItsOutput()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = Engine("lingers", Timeout).Fill(Question(Price));

        Assert.Equal("12.50", answer?.Replies[0].Value);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(5), "the run waited for the process it left: " + started.Elapsed);
    }

    [Fact]
    public void NeitherWaitsForNorHoldsARunForAProcessThatEscapedItHoldingItsOutput()
    {
        OnUnix();
        using var one = new CopilotCliEngine(scripts.Path("escapes"), "gpt-4.1", TimeSpan.FromSeconds(3), 1, null, EnabledSpaces.Every(), Warn);
        var started = Stopwatch.StartNew();

        var first = one.Fill(Question(Price));
        var second = one.Fill(Question(Price));

        Assert.True(first is not null && second is not null, string.Join("; ", warnings));
        Assert.Equal("12.50", first?.Replies[0].Value);
        Assert.Equal("12.50", second?.Replies[0].Value);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(6), "the run waited for the process that escaped it: " + started.Elapsed);
    }

    [Fact]
    public void RunsARelativeExecutableFromTheCurrentFolderNotFromItsEmptyOne()
    {
        OnUnix();
        var relative = Path.GetRelativePath(Directory.GetCurrentDirectory(), scripts.Path("answers"));

        var answer = new CopilotCliEngine(relative, "gpt-4.1", Timeout, 1, null, EnabledSpaces.Every(), Warn).Fill(Question(Price));

        Assert.Equal("12.50", answer?.Replies[0].Value);
    }

    private static AiQuestion Question(params AskedField[] fields) => new(Copilot, [.. fields]);

    private CopilotCliEngine Engine(string script, TimeSpan timeout) =>
        new(scripts.Path(script), "gpt-4.1", timeout, 2, null, EnabledSpaces.Every(), Warn);

    private void Warn(string warning)
    {
        lock (warnings)
        {
            warnings.Add(warning);
        }
    }

    /// <summary>Each enabled engine as « provider model ».</summary>
    private static List<string> Described(CopilotCliEngine engine) => [.. engine.Enabled().Select(enabled => enabled.Provider.Identifier + " " + enabled.Model)];
}
