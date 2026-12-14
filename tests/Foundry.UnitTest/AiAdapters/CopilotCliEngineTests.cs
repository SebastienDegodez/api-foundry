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
[Collection(AiTimingGroup.Name)]
public sealed class CopilotCliEngineTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>Wall-clock bounds only catch a hang: the CI runner is slow and runs tests in parallel.</summary>
    private static readonly TimeSpan HangBound = TimeSpan.FromSeconds(45);
    private static readonly AiProvider Copilot = new("copilot-cli");
    private static readonly AskedField Price = new("POST /pastry", "request.body.price", "price", "{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}");
    private static readonly AskedField Name = new("POST /pastry", "request.body.name", "name", "{\"type\":\"string\"}");

    private readonly CopilotScripts scripts = new();
    private readonly List<string> warnings = [];

    public void Dispose() => scripts.Dispose();

    private static void OnUnix() => Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");

    [Fact]
    public async Task AnswersEachGapByItsNumberWithTheModelThatAnswered()
    {
        OnUnix();

        var answer = await Engine("answers", Timeout).FillAsync(Question(Price, Name, Price, Price, Price), TestContext.Current.CancellationToken);

        Assert.Equal(
            new AiAnswer("gpt-4.1", [new AiReply("12.50", null), new AiReply("\"Millefeuille\"", null), new AiReply(null, null), new AiReply("true", null), new AiReply(null, null)]),
            answer);
    }

    [Fact]
    public async Task AnswersEachGapAsynchronouslyWithTheModelThatAnswered()
    {
        OnUnix();

        var answer = await Engine("answers", Timeout).FillAsync(Question(Price, Name, Price, Price, Price), TestContext.Current.CancellationToken);

        Assert.Equal(
            new AiAnswer("gpt-4.1", [new AiReply("12.50", null), new AiReply("\"Millefeuille\"", null), new AiReply(null, null), new AiReply("true", null), new AiReply(null, null)]),
            answer);
    }

    [Fact]
    public async Task AnswersNothingAsynchronouslyForAnotherProviderOrWhenNotEnabled()
    {
        OnUnix();

        Assert.Null(await Engine("answers", Timeout).FillAsync(new AiQuestion(new AiProvider("openai"), [Price]), TestContext.Current.CancellationToken));
        Assert.Null(await new CopilotCliEngine(null, null, Timeout).FillAsync(Question(Price), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnswersNothingAsynchronouslyWhenItDoesNotEndInTime()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = await Engine("slow", TimeSpan.FromMilliseconds(300)).FillAsync(Question(Price), TestContext.Current.CancellationToken);

        Assert.Null(answer);
        Assert.True(started.Elapsed < HangBound, "the run was not cut at its timeout: " + started.Elapsed);
        Assert.Contains(warnings, warning => warning.Contains("did not answer in time", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AFailingExecutableIsNoAnswerAsynchronously()
    {
        OnUnix();

        Assert.Null(await Engine("fails", Timeout).FillAsync(Question(Price), TestContext.Current.CancellationToken));
        Assert.Contains(warnings, warning => warning.Contains("exit code", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ARunItsCallerCancelsIsCancelledAndItsProcessKilled()
    {
        OnUnix();
        var environment = new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH")!, ["COPILOT_HOME"] = scripts.Folder };
        using var engine = new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("marksItsEnd"), "gpt-4.1", Timeout, 1, environment), EnabledSpaces.Every(), Warn);
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var asked = engine.FillAsync(Question(Price), caller.Token).AsTask();
        await Marked(Path.Combine(scripts.Folder, "started"));
        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => asked);
        await Task.Delay(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);
        Assert.False(File.Exists(Path.Combine(scripts.Folder, "finished")), "the process went on after its caller cancelled");
    }

    [Fact]
    public async Task AShutdownBetweenItsCheckAndTheSlotAnswersNothingSynchronously()
    {
        OnUnix();
        CopilotCliEngine? engine = null;
        engine = new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("answers"), "gpt-4.1", Timeout, 2, null), EnabledSpaces.Every(), Warn) { AfterShutdownCheck = () => engine!.Dispose() };

        Assert.Null(await engine.FillAsync(Question(Price), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnAlreadyCancelledCallerStartsNothing()
    {
        OnUnix();
        using var caller = new CancellationTokenSource();
        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Engine("answers", Timeout).FillAsync(Question(Price), caller.Token));
    }

    [Fact]
    public async Task PassesTheQuestionAsOneArgumentAmongAFixedListNeverThroughAShell()
    {
        OnUnix();
        var marker = Path.Combine(scripts.Folder, "injected");
        var hostile = new AskedField("POST /pastry", "request.body.name", "\"; touch " + marker + "; echo \"", "$(touch " + marker + ") `touch " + marker + "`");

        var answer = await Engine("arguments", Timeout).FillAsync(Question(hostile), TestContext.Current.CancellationToken);

        Assert.Equal("6", answer?.Replies[0].Value);
        Assert.False(File.Exists(marker), "a value of the question ran as a command");
    }

    [Fact]
    public async Task RunsWithOnlyAnswerOutputItsModelNeitherShellNorWriteToolsAndNoBuiltInMcpServer()
    {
        OnUnix();

        var answer = await Engine("arguments", Timeout).FillAsync(Question(Price, Name), TestContext.Current.CancellationToken);

        Assert.Equal("\"yes -s --model=gpt-4.1 --deny-tool=shell --deny-tool=write --disable-builtin-mcps\"", answer?.Replies[1].Value);
    }

    [Fact]
    public async Task ASkillAddsNoArgumentNorToolWhateverItsText()
    {
        OnUnix();
        var question = new AiQuestion(Copilot, [Price, Name], [new AskedSkill("hostile", "--allow-all-tools", "\" --allow-all-tools --yolo; rm -rf / \n--add-dir=/ $(touch /tmp/x)")]);

        var answer = await Engine("arguments", Timeout).FillAsync(question, TestContext.Current.CancellationToken);

        Assert.Equal("6", answer?.Replies[0].Value);
        Assert.Equal("\"yes -s --model=gpt-4.1 --deny-tool=shell --deny-tool=write --disable-builtin-mcps\"", answer?.Replies[1].Value);
    }

    [Fact]
    public async Task SendsTheSkillsInItsPromptAndReadsTheSkillEachAnswerNames()
    {
        OnUnix();
        var question = new AiQuestion(Copilot, [Name, Price, Price], [new AskedSkill("acme-contract-numbers", "Contract numbers", "contractNumber: CT-AAAA-NNNNNN")]);

        var answer = await Engine("skilled", Timeout).FillAsync(question, TestContext.Current.CancellationToken);

        Assert.Equal(
            new AiAnswer("gpt-4.1", [new AiReply("\"CT-2026-000123\"", "acme-contract-numbers"), new AiReply("7", "invented"), new AiReply("true", null)]),
            answer);
    }

    [Fact]
    public async Task AnswersNothingWhenItDoesNotEndInTime()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = await Engine("slow", TimeSpan.FromMilliseconds(300)).FillAsync(Question(Price), TestContext.Current.CancellationToken);

        Assert.Null(answer);
        Assert.True(started.Elapsed < HangBound, "the run was not cut at its timeout: " + started.Elapsed);
        Assert.Contains(warnings, warning => warning.Contains("did not answer in time", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnswersNothingWhenItsOutputGoesBeyondItsBound()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = await Engine("flood", Timeout).FillAsync(Question(Price), TestContext.Current.CancellationToken);

        Assert.Null(answer);
        Assert.True(started.Elapsed < HangBound, "the output was not cut at its bound: " + started.Elapsed);
    }

    [Fact]
    public async Task AnswersNothingWhenItFails()
    {
        OnUnix();

        Assert.Null(await Engine("fails", Timeout).FillAsync(Question(Price), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnswersNothingWithoutAJsonObject()
    {
        OnUnix();

        Assert.Null(await Engine("prose", Timeout).FillAsync(Question(Price), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnswersNothingForANumberWithAHugeExponentButKeepsTheOthers()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = await Engine("huge", Timeout).FillAsync(Question(Price, Price, Price), TestContext.Current.CancellationToken);

        Assert.Equal([null, "12.50", null], answer?.Replies.Select(reply => reply.Value));
        Assert.True(started.Elapsed < HangBound, "the number was written out");
    }

    [Fact]
    public async Task AnswersNothingWhenANumberOverflowsItsExponent()
    {
        OnUnix();

        Assert.Null(await Engine("overflow", Timeout).FillAsync(Question(Price, Price), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task IsNotEnabledAndAnswersNothingWhenItsExecutableCannotBeRun()
    {
        var missing = new CopilotCliEngine(scripts.Path("missing"), "gpt-4.1", Timeout);

        Assert.Empty(missing.Enabled());
        Assert.Null(await missing.FillAsync(Question(Price), TestContext.Current.CancellationToken));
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

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(-0.001)]
    [InlineData(7_200_000)]
    public void ATimeoutThatEndsNoRunOrEveryRunStopsTheStartNamingTheSetting(double seconds)
    {
        var refused = Assert.Throws<ArgumentException>(() => new CopilotCliEngine(scripts.Path("answers"), "gpt-4.1", TimeSpan.FromSeconds(seconds)));

        Assert.Contains("foundry.ai.copilot-cli.timeout", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FindsABareExecutableNameOnThePath()
    {
        OnUnix();
        var onPath = new CopilotCliEngine(new CopilotCliEngineOptions("answers", "gpt-4.1", Timeout, 1, new Dictionary<string, string> { ["PATH"] = "/nonexistent" + Path.PathSeparator + scripts.Folder }), EnabledSpaces.Every(), Warn);

        Assert.Equal(["copilot-cli gpt-4.1"], Described(onPath));
        Assert.Equal("12.50", (await onPath.FillAsync(Question(Price), TestContext.Current.CancellationToken))?.Replies[0].Value);
        Assert.Empty(new CopilotCliEngine(new CopilotCliEngineOptions("answers", "gpt-4.1", Timeout, 1, new Dictionary<string, string>()), EnabledSpaces.Every(), Warn).Enabled());
    }

    [Fact]
    public async Task IsEnabledWithItsModelOnlyWhenTheInstanceNamesItsExecutableAndAModel()
    {
        OnUnix();

        Assert.Equal(["copilot-cli gpt-4.1"], Described(Engine("answers", Timeout)));
        Assert.Empty(new CopilotCliEngine(null, "gpt-4.1", Timeout).Enabled());
        Assert.Empty(new CopilotCliEngine(scripts.Path("answers"), null, Timeout).Enabled());
        Assert.Empty(new CopilotCliEngine(scripts.Path("answers"), "gpt 4; rm", Timeout).Enabled());
        Assert.Null(await new CopilotCliEngine(null, "gpt-4.1", Timeout).FillAsync(Question(Price), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void IsEnabledForTheTeamSpacesTheAdministratorNamedAndShowsWhereItsTokenComesFrom()
    {
        OnUnix();
        var spaces = EnabledSpaces.Only([new TeamSpaceId("payments-team")]);
        var engine = new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("answers"), "gpt-4.1", Timeout, 1, null), spaces, Warn);

        var enabled = Assert.Single(engine.Enabled());

        Assert.Equal(new EnabledEngine(Copilot, "gpt-4.1", spaces, new EngineConnection(scripts.Path("answers"), "COPILOT_GITHUB_TOKEN")), enabled);
    }

    [Fact]
    public async Task AnswersOnlyForCopilotCli()
    {
        OnUnix();

        Assert.Null(await Engine("answers", Timeout).FillAsync(new AiQuestion(new AiProvider("openai"), [Price]), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PassesOnlyItsPathHomeTokenAndProxyNeverAnotherSecret()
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

        var names = (await new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("environment"), "gpt-4.1", Timeout, 1, instance), EnabledSpaces.Every(), Warn)
            .FillAsync(Question(Name), TestContext.Current.CancellationToken))?.Replies[0].Value ?? throw new InvalidOperationException("no answer");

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
        var environment = new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH")!, ["COPILOT_HOME"] = scripts.Folder };
        using var one = new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("holds"), "gpt-4.1", TimeSpan.FromMinutes(2), 1, environment), EnabledSpaces.Every(), Warn);
        var first = Task.Run(async () => await one.FillAsync(Question(Price), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        await Marked(Path.Combine(scripts.Folder, "started"));

        var second = await one.FillAsync(Question(Price), TestContext.Current.CancellationToken);
        File.WriteAllText(Path.Combine(scripts.Folder, "release"), "");

        Assert.Null(second);
        Assert.Equal("12.50", (await first)?.Replies[0].Value);
        Assert.Contains(warnings, warning => warning.Contains("already runs as many times as allowed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AProcessThatKeepsWritingAfterItsParentEndedIsNoAnswerPastTheDeadline()
    {
        OnUnix();
        using var one = new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("drips"), "gpt-4.1", TimeSpan.FromSeconds(3), 1, null), EnabledSpaces.Every(), Warn);

        Assert.Null(await one.FillAsync(Question(Price), TestContext.Current.CancellationToken));
        Assert.Contains(warnings, warning => warning.Contains("did not answer in time", StringComparison.Ordinal));
    }

    /// <summary>Waits, within a bound that only catches a hang, until the file exists.</summary>
    private static async Task Marked(string marker)
    {
        var until = DateTimeOffset.UtcNow.AddSeconds(60);
        while (!File.Exists(marker))
        {
            Assert.True(DateTimeOffset.UtcNow < until, "the first run never started");
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task KeepsTheAnswerOfARunThatLeavesAProcessHoldingItsOutput()
    {
        OnUnix();
        var started = Stopwatch.StartNew();

        var answer = await Engine("lingers", Timeout).FillAsync(Question(Price), TestContext.Current.CancellationToken);

        Assert.Equal("12.50", answer?.Replies[0].Value);
        Assert.True(started.Elapsed < HangBound, "the run waited for the process it left: " + started.Elapsed);
    }

    [Fact]
    public async Task NeitherWaitsForNorHoldsARunForAProcessThatEscapedItHoldingItsOutput()
    {
        OnUnix();
        using var one = new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("escapes"), "gpt-4.1", TimeSpan.FromSeconds(30), 1, null), EnabledSpaces.Every(), Warn);
        var started = Stopwatch.StartNew();

        var first = await one.FillAsync(Question(Price), TestContext.Current.CancellationToken);
        var second = await one.FillAsync(Question(Price), TestContext.Current.CancellationToken);

        Assert.True(first is not null && second is not null, string.Join("; ", warnings));
        Assert.Equal("12.50", first?.Replies[0].Value);
        Assert.Equal("12.50", second?.Replies[0].Value);
        Assert.True(started.Elapsed < HangBound, "the run waited for the process that escaped it: " + started.Elapsed);
    }

    [Fact]
    public async Task RunsARelativeExecutableFromTheCurrentFolderNotFromItsEmptyOne()
    {
        OnUnix();
        var relative = Path.GetRelativePath(Directory.GetCurrentDirectory(), scripts.Path("answers"));

        var answer = await new CopilotCliEngine(new CopilotCliEngineOptions(relative, "gpt-4.1", Timeout, 1, null), EnabledSpaces.Every(), Warn).FillAsync(Question(Price), TestContext.Current.CancellationToken);

        Assert.Equal("12.50", answer?.Replies[0].Value);
    }

    private static AiQuestion Question(params AskedField[] fields) => new(Copilot, [.. fields]);

    private CopilotCliEngine Engine(string script, TimeSpan timeout) =>
        new(new CopilotCliEngineOptions(scripts.Path(script), "gpt-4.1", timeout, 2, null), EnabledSpaces.Every(), Warn);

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
