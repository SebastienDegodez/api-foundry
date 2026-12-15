using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The settings of the OpenAI-compatible engine (E4.5): only the instance's, its key never sent in clear nor shown. Its
/// exchanges with an endpoint are proven against Microcks by <c>OpenAiCompatibleEngineTests</c> of the integration suite.
/// </summary>
public sealed class OpenAiCompatibleEngineTests : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    // A refused connection answers at once; a loaded runner must not turn it into a missed deadline.
    private static readonly TimeSpan RefusalPatience = TimeSpan.FromSeconds(30);
    private static readonly EnabledSpaces Payments = EnabledSpaces.Only([new TeamSpaceId("payments-team")]);
    private static readonly AiQuestion Price = new(new AiProvider("openai"), [new AskedField("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}")]);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-openai-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void IsEnabledWithItsModelTheSpacesItServesAndWhereItsKeyComesFrom()
    {
        var key = Key("sk-test-0123456789\n");

        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1/"), "gpt-4o-mini", key, Timeout, 1), Payments);

        var enabled = Assert.Single(engine.Enabled());
        Assert.Equal(new EnabledEngine(new AiProvider("openai"), "gpt-4o-mini", Payments, new EngineConnection("https://api.openai.com/v1/", key)), enabled);
        Assert.DoesNotContain("sk-test", enabled.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void PlainHttpIsAcceptedWithoutKeyOrOnTheLoopbackInterface()
    {
        var key = Key("sk-test");

        using var withoutKey = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://ollama.models.svc:11434/v1"), "llama3.1:8b", null, Timeout, 1), Payments);
        using var loopback = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:8080/v1"), "gpt-4o-mini", key, Timeout, 1), Payments);
        using var address = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://127.0.0.1:8080/v1"), "gpt-4o-mini", key, Timeout, 1), Payments);

        Assert.Single(withoutKey.Enabled());
        Assert.Single(loopback.Enabled());
        Assert.Single(address.Enabled());
    }

    [Theory]
    [InlineData("http://llm.example.com/v1")]
    [InlineData("ftp://llm.example.com/v1")]
    [InlineData("https://user:pass@llm.example.com/v1")]
    [InlineData("https://llm.example.com/v1?redirect=http://evil")]
    [InlineData("https://llm.example.com/v1#x")]
    [InlineData("/v1")]
    public void AUrlThatWouldLeakTheKeyOrIsNoEndpointStopsTheStart(string url)
    {
        var key = Key("sk-test");

        Assert.Throws<ArgumentException>(() => new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri(url, UriKind.RelativeOrAbsolute), "gpt-4o-mini", key, Timeout, 1), Payments));
    }

    [Theory]
    [InlineData("")]
    [InlineData("gpt 4; rm -rf")]
    [InlineData("-model")]
    [InlineData(null)]
    public void AModelThatIsNotAModelNameStopsTheStart(string? model) =>
        Assert.Throws<ArgumentException>(() => new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), model, null, Timeout, 1), Payments));

    [Fact]
    public void AKeyFileThatIsAbsentStopsTheStart()
    {
        var url = new Uri("https://api.openai.com/v1");

        Assert.Throws<ArgumentException>(() => new OpenAiCompatibleEngine(new OpenAiEngineOptions(url, "gpt-4o-mini", Path.Combine(folder, "absent"), Timeout, 1), Payments, Quiet));
        Assert.Throws<ArgumentException>(() => new OpenAiCompatibleEngine(new OpenAiEngineOptions(url, "gpt-4o-mini", Key(string.Empty), Timeout, 1), Payments, Quiet));
    }

    [Theory]
    [InlineData("  \n")]
    [InlineData("sk-one\nsk-two")]
    [InlineData("clé-sk")]
    public async Task AKeyFileThatHoldsNoKeyIsReadAtTheFirstCallAndAnswersNothingWithAWarning(string content)
    {
        var warnings = new List<string>();
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), "gpt-4o-mini", Key(content), Timeout, 1), Payments, warnings.Add);

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Contains("holds no key", Assert.Single(warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyFileTooLongIsReadAtTheFirstCallAndAnswersNothingWithAWarning()
    {
        var warnings = new List<string>();
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), "gpt-4o-mini", Key(new string('k', 5000)), Timeout, 1), Payments, warnings.Add);

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Contains("too long", Assert.Single(warnings), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("  \n")]
    [InlineData("sk-one\nsk-two")]
    [InlineData("clé-sk")]
    public async Task AKeyFileThatHoldsNoKeyStopsTheStartCheckNamingTheSetting(string content)
    {
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), "gpt-4o-mini", Key(content), Timeout, 1), Payments, Quiet);

        var refused = await Assert.ThrowsAsync<ArgumentException>(() => engine.CheckKeyAsync(TestContext.Current.CancellationToken));

        Assert.Contains("foundry.ai.openai.key-path", refused.Message, StringComparison.Ordinal);
        Assert.Equal("keyFile", refused.ParamName);
    }

    [Fact]
    public async Task AKeyFileTooLongStopsTheStartCheck()
    {
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), "gpt-4o-mini", Key(new string('k', 5000)), Timeout, 1), Payments, Quiet);

        await Assert.ThrowsAsync<ArgumentException>(() => engine.CheckKeyAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AKeyFileWithAKeyPassesTheStartCheck()
    {
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), "gpt-4o-mini", Key("sk-test"), Timeout, 1), Payments, Quiet);

        await engine.CheckKeyAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task AnEngineWithNoKeyFileHasNothingToCheck()
    {
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, Timeout, 1), Payments, Quiet);

        await engine.CheckKeyAsync(TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3_000_000)]
    public void ATimeoutThatEndsNoCallOrEveryCallStopsTheStartNamingTheSetting(int seconds)
    {
        var refused = Assert.Throws<ArgumentException>(() => new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), "gpt-4o-mini", null, TimeSpan.FromSeconds(seconds), 1), Payments));

        Assert.Contains("foundry.ai.openai.timeout", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AKeyFileThatCannotBeMeasuredIsNoKey()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "/dev/null is a Unix device");

        Assert.Throws<ArgumentException>(() => new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("https://api.openai.com/v1"), "gpt-4o-mini", "/dev/zero", Timeout, 1), Payments, Quiet));
    }

    [Fact]
    public async Task AnswersOnlyForItsProvider()
    {
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, Timeout, 1), Payments);

        Assert.Null(await engine.FillAsync(new AiQuestion(new AiProvider("copilot-cli"), Price.Fields), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnEndpointThatCannotBeReachedIsNoAnswer()
    {
        var warnings = new List<string>();
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, RefusalPatience, 1), Payments, warnings.Add);

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Contains("could not be reached", Assert.Single(warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyRemovedSinceTheStartIsNoAnswer()
    {
        var warnings = new List<string>();
        var key = Key("sk-test");
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", key, Timeout, 1), Payments, warnings.Add);
        File.Delete(key);

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Contains("not a regular file with a key", Assert.Single(warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnswersAsynchronouslyOnlyForItsProvider()
    {
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, Timeout, 1), Payments);

        Assert.Null(await engine.FillAsync(new AiQuestion(new AiProvider("copilot-cli"), Price.Fields), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnEndpointThatCannotBeReachedIsNoAnswerAsynchronously()
    {
        var warnings = new List<string>();
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, RefusalPatience, 1), Payments, warnings.Add);

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Contains("could not be reached", Assert.Single(warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyRemovedSinceTheStartIsNoAnswerAsynchronously()
    {
        var warnings = new List<string>();
        var key = Key("sk-test");
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", key, Timeout, 1), Payments, warnings.Add);
        File.Delete(key);

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Contains("not a regular file with a key", Assert.Single(warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AQuestionAfterTheShutdownIsNoAnswer()
    {
        var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, Timeout, 1), Payments, Quiet);
        engine.Dispose();

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ACallItsCallerCancelsIsCancelled()
    {
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, Timeout, 1), Payments, Quiet);
        using var caller = new CancellationTokenSource();
        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await engine.FillAsync(Price, caller.Token));
    }

    [Fact]
    public async Task ACallItsCallerCancelsWhileTheEndpointHoldsItIsCancelled()
    {
        using var endpoint = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        endpoint.Start();
        var port = ((System.Net.IPEndPoint)endpoint.LocalEndpoint).Port;
        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri($"http://127.0.0.1:{port}/v1"), "gpt-4o-mini", null, TimeSpan.FromMinutes(2), 1), Payments, Quiet);
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var asked = engine.FillAsync(Price, caller.Token).AsTask();
        using var held = await endpoint.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
        await caller.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => asked);
    }

    [Fact]
    public async Task AShutdownBetweenItsCheckAndTheSlotAnswersNothingSynchronously()
    {
        OpenAiCompatibleEngine? engine = null;
        engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", null, Timeout, 1), Payments, Quiet, null) { AfterShutdownCheck = () => engine!.Dispose() };

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
    }

    private static void Quiet(string warning)
    {
    }

    private string Key(string text)
    {
        var file = Path.Combine(folder, "key-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(file, text);
        return file;
    }
}
