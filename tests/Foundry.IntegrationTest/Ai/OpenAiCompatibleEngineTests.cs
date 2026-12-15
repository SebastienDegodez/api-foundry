using System.Diagnostics;
using System.Net;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Ai;

/// <summary>
/// The OpenAI-compatible engine against an endpoint simulated by a real Microcks (PRD §11 Tests): its answer, and every
/// failure of a provider read as no answer, never an error (E4.5), a redirect included; the key sent as a Bearer token;
/// the skills of the prompt. The request's model picks Microcks' answer, and the keyed service answers only the right key.
/// Needs Docker (Testcontainers).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OpenAiCompatibleEngineTests(SharedInfrastructure infrastructure) : IDisposable, IClassFixture<StartedContainers>
{
    private static readonly AiProvider OpenAi = new("openai");
    private static readonly AiQuestion Price = new(OpenAi, [new AskedField("POST /pastry", "request.body.price", "price", "{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}")]);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly string keys = Directory.CreateTempSubdirectory("foundry-openai-keys-").FullName;
    private readonly List<OpenAiCompatibleEngine> engines = [];
    private readonly List<string> warnings = [];

    public void Dispose()
    {
        engines.ForEach(engine => engine.Dispose());
        Directory.Delete(keys, recursive: true);
    }

    [Fact]
    public async Task AnswersWithTheModelVersionOfTheProviderAndOneValuePerGap()
    {
        var answer = await Engine("gpt-4o-mini", Timeout).FillAsync(Price, TestContext.Current.CancellationToken);

        Assert.Equal(new AiAnswer("gpt-4o-mini", [new AiReply("12.50", null)]), answer);
    }

    [Fact]
    public async Task AnswersWithTheModelVersionOfTheProviderAndOneValuePerGapSynchronously()
    {
        var answer = await Engine("gpt-4o-mini", Timeout).FillAsync(Price, TestContext.Current.CancellationToken);

        Assert.Equal(new AiAnswer("gpt-4o-mini", [new AiReply("12.50", null)]), answer);
    }

    [Fact]
    public async Task AQuotaExceededIsNoAnswer() => Assert.Null(await Engine("quota-model", Timeout).FillAsync(Price, TestContext.Current.CancellationToken));

    [Fact]
    public async Task AFailureOfTheProviderIsNoAnswer()
    {
        Assert.Null(await Engine("failing-model", Timeout).FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Contains(warnings, warning => warning.Contains("answered 500", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ANumberOfABillionDigitsIsNoValue() =>
        Assert.Equal(new AiAnswer("huge-model", [new AiReply(null, null)]), await Engine("huge-model", Timeout).FillAsync(Price, TestContext.Current.CancellationToken));

    [Fact]
    public async Task ProseIsNoAnswer() => Assert.Null(await Engine("prose-model", Timeout).FillAsync(Price, TestContext.Current.CancellationToken));

    [Fact]
    public async Task AnEndpointLaterThanTheTimeoutIsNoAnswerWithinTheTimeout()
    {
        var slow = Engine("gpt-4o-mini", TimeSpan.FromMilliseconds(500), OpenAiSimulation.SlowUrl(infrastructure));
        var started = Stopwatch.StartNew();

        Assert.Null(await slow.FillAsync(Price, TestContext.Current.CancellationToken));

        Assert.True(started.Elapsed < TimeSpan.FromSeconds(30), "answered after " + started.Elapsed);
        Assert.Contains(warnings, warning => warning.Contains("did not answer in time", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnswersNothingBeyondItsConcurrentCallsWithoutWaiting()
    {
        // A real HTTP listener that tells when it holds the first call and answers it when released: no guess on timing.
        var port = FreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/v1/");
        listener.Start();
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var served = Task.Run(
            async () =>
            {
                var context = await listener.GetContextAsync();
                held.SetResult();
                await release.Task;
                var completion = """{"model":"gpt-4o-mini","choices":[{"message":{"role":"assistant","content":"{\"1\": 12.50}"}}]}"""u8.ToArray();
                await context.Response.OutputStream.WriteAsync(completion);
                context.Response.Close();
            },
            TestContext.Current.CancellationToken);
        var one = Engine("gpt-4o-mini", TimeSpan.FromMinutes(2), new Uri($"http://127.0.0.1:{port}/v1"));
        var first = one.FillAsync(Price, TestContext.Current.CancellationToken).AsTask();
        await held.Task.WaitAsync(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken);

        var second = await one.FillAsync(Price, TestContext.Current.CancellationToken);
        release.SetResult();

        Assert.Null(second);
        Assert.Equal("gpt-4o-mini", (await first)?.Model);
        await served;
        Assert.Contains(warnings, warning => warning.Contains("already called as many times as allowed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnswersNothingBeyondItsConcurrentCallsWithoutWaitingSynchronously()
    {
        // A real HTTP listener that tells when it holds the first call and answers it when released: no guess on timing.
        var port = FreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/v1/");
        listener.Start();
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var served = Task.Run(
            async () =>
            {
                var context = await listener.GetContextAsync();
                held.SetResult();
                await release.Task;
                var completion = """{"model":"gpt-4o-mini","choices":[{"message":{"role":"assistant","content":"{\"1\": 12.50}"}}]}"""u8.ToArray();
                await context.Response.OutputStream.WriteAsync(completion);
                context.Response.Close();
            },
            TestContext.Current.CancellationToken);
        var one = Engine("gpt-4o-mini", TimeSpan.FromMinutes(2), new Uri($"http://127.0.0.1:{port}/v1"));
        var first = Task.Run(async () => await one.FillAsync(Price, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        await held.Task.WaitAsync(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken);

        var second = await one.FillAsync(Price, TestContext.Current.CancellationToken);
        release.SetResult();

        Assert.Null(second);
        Assert.Equal("gpt-4o-mini", (await first)?.Model);
        await served;
        Assert.Contains(warnings, warning => warning.Contains("already called as many times as allowed", StringComparison.Ordinal));
    }

    private static int FreePort()
    {
        using var socket = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }

    [Fact]
    public async Task ARedirectIsNoAnswerItsBodyNeverRead()
    {
        using var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false });
        using var content = new StringContent("{\"model\": \"redirect-model\", \"messages\": [{\"role\": \"user\", \"content\": \"1.\"}]}", System.Text.Encoding.UTF8, "application/json");
        using var redirect = await client.PostAsync(new Uri(OpenAiSimulation.PlainUrl(infrastructure) + "/chat/completions"), content, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
        Assert.Equal("https://elsewhere.example.com/v1/chat/completions", redirect.Headers.Location?.ToString());
        Assert.Contains("12.50", await redirect.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);

        Assert.Null(await Engine("redirect-model", Timeout).FillAsync(Price, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheKeyOfItsFileTravelsAsABearerTokenOverTheLoopbackInterface()
    {
        var url = OpenAiSimulation.KeyedUrl(infrastructure);
        Assert.True(url.Host is "localhost" or "127.0.0.1", "the simulation is not on the loopback interface: " + url);

        var keyed = await Engine("gpt-4o-mini", Timeout, url, Key(OpenAiSimulation.Key + "\n")).FillAsync(Price, TestContext.Current.CancellationToken);

        Assert.Equal(new AiAnswer("gpt-4o-mini", [new AiReply("12.50", null)]), keyed);
        Assert.Null(await Engine("gpt-4o-mini", Timeout, url, Key("another-key")).FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Null(await Engine("gpt-4o-mini", Timeout, url).FillAsync(Price, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ASkillOfThePromptShapesTheValuesAndIsNamedByTheAnswer()
    {
        var engine = Engine("gpt-4o-mini", Timeout, OpenAiSimulation.SkillsUrl(infrastructure));
        var skills = new ValueList<AskedSkill>(
        [
            new AskedSkill("acme-contract-numbers", "Contract numbers", "contractNumber: CT-AAAA-NNNNNN"),
            new AskedSkill("payments-iban-rules", "Payment references", "reference: PAY-FR-NNNNNNNN"),
        ]);
        var fields = new ValueList<AskedField>([new AskedField("POST /contracts", "request.body.contractNumber", "contractNumber", "{\"type\":\"string\"}"), new AskedField("POST /payments", "request.body.reference", "reference", "{\"type\":\"string\"}")]);

        var shaped = await engine.FillAsync(new AiQuestion(OpenAi, fields, skills), TestContext.Current.CancellationToken);
        var europe = await engine.FillAsync(new AiQuestion(OpenAi, fields, [skills[0], skills[1] with { Instructions = "reference: PAY-EU-NNNNNNNN" }]), TestContext.Current.CancellationToken);
        var plain = await engine.FillAsync(new AiQuestion(OpenAi, fields), TestContext.Current.CancellationToken);

        Assert.Equal(
            new AiAnswer("gpt-4o-mini", [new AiReply("\"CT-2026-000123\"", "acme-contract-numbers"), new AiReply("\"PAY-FR-12345678\"", "payments-iban-rules")]),
            shaped);
        Assert.Equal("\"PAY-EU-12345678\"", europe?.Replies[1].Value);
        Assert.Equal(new AiAnswer("gpt-4o-mini", [new AiReply("\"NO-SKILL-1\"", null), new AiReply(null, null)]), plain);
    }

    private OpenAiCompatibleEngine Engine(string model, TimeSpan timeout, Uri? url = null, string? key = null)
    {
        var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(url ?? OpenAiSimulation.PlainUrl(infrastructure), model, key, timeout, 1), EnabledSpaces.Every(), warning => { lock (warnings) { warnings.Add(warning); } });
        engines.Add(engine);
        return engine;
    }

    private string Key(string text)
    {
        var file = Path.Combine(keys, "key-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(file, text);
        return file;
    }
}
