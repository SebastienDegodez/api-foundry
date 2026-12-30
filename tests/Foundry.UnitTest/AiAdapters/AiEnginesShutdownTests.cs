using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// An AI call in flight when the host shuts down (DI disposes <see cref="InstanceAiEngines"/>, which disposes its engines):
/// the port never throws, so the call ends quickly and answers none, never with an <see cref="ObjectDisposedException"/>
/// from a cap or a connection already disposed; a question asked after the engines are disposed answers none too. Every
/// wait is bounded by a wide hang bound.
/// </summary>
[Collection(AiTimingGroup.Name)]
public sealed class AiEnginesShutdownTests : IDisposable
{
    private static readonly TimeSpan HangBound = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);
    private static readonly AskedField Price = new("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}");

    private readonly CopilotScripts scripts = new();
    private readonly List<string> warnings = [];

    public void Dispose()
    {
        File.WriteAllText(Path.Combine(scripts.Folder, "release"), string.Empty);
        scripts.Dispose();
    }

    [Fact]
    public async Task ACopilotRunInFlightAtShutdownAnswersNoneWhenItEndsAfterwards()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");
        var engines = new InstanceAiEngines([Copilot()]);
        var called = Task.Run(async () => await engines.FillAsync(Question("copilot-cli"), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        await Marked(Path.Combine(scripts.Folder, "started"));

        engines.Dispose();
        File.WriteAllText(Path.Combine(scripts.Folder, "release"), string.Empty);

        Assert.True(await Ended(called), "the call did not end");
        Assert.Null(await called);
    }

    [Fact]
    public async Task ACopilotRunInFlightAtShutdownEndsWithoutWaitingForItsExecutable()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");
        var engines = new InstanceAiEngines([Copilot()]);
        var called = Task.Run(async () => await engines.FillAsync(Question("copilot-cli"), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        await Marked(Path.Combine(scripts.Folder, "started"));

        engines.Dispose();

        Assert.True(await Ended(called), "the call went on after the shutdown");
        Assert.Null(await called);
    }

    [Fact]
    public async Task TheProcessOfACopilotRunInFlightIsKilledWhenDisposeReturns()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");
        var environment = new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH")!, ["COPILOT_HOME"] = scripts.Folder };
        var engine = new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("holdsWithPid"), "gpt-4.1", Timeout, 1, environment), EnabledSpaces.Every(), warnings.Add);
        var called = Task.Run(async () => await engine.FillAsync(Question("copilot-cli"), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        await Marked(Path.Combine(scripts.Folder, "started"));
        var pid = int.Parse((await File.ReadAllTextAsync(Path.Combine(scripts.Folder, "pid"), TestContext.Current.CancellationToken)).Trim(), System.Globalization.CultureInfo.InvariantCulture);

        engine.Dispose();

        // Gone, or killed and not yet collected by its parent (a zombie): it runs no more. The kill is a signal, delivered
        // asynchronously by the system, so the state is polled within a bound that only catches a process that never ends.
        var until = DateTime.UtcNow + HangBound;
        while (State(pid) is not ("" or ['Z', ..]) && DateTime.UtcNow < until)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        Assert.True(State(pid) is "" or ['Z', ..], "the process still runs after Dispose: " + State(pid));
        Assert.Null(await called);
    }

    private static string State(int pid)
    {
        using var ps = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/bin/ps", ["-o", "state=", "-p", pid.ToString(System.Globalization.CultureInfo.InvariantCulture)]) { RedirectStandardOutput = true, UseShellExecute = false })!;
        var state = ps.StandardOutput.ReadToEnd().Trim();
        ps.WaitForExit();
        return state;
    }

    [Fact]
    public async Task ACopilotQuestionAfterTheShutdownAnswersNoneWithoutRunningAnything()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The scripts of Copilot CLI are shell scripts");
        var engines = new InstanceAiEngines([Copilot()]);
        engines.Dispose();

        Assert.Null(await engines.FillAsync(Question("copilot-cli"), TestContext.Current.CancellationToken));
        Assert.False(File.Exists(Path.Combine(scripts.Folder, "started")), "an executable was run after the shutdown");
    }

    [Fact]
    public async Task AnOpenAiCallInFlightAtShutdownAnswersNoneWhenTheEndpointAnswersAfterwards()
    {
        using var endpoint = new HoldingEndpoint();
        var engines = new InstanceAiEngines([OpenAi(endpoint)]);
        var called = Task.Run(async () => await engines.FillAsync(Question("openai"), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        await endpoint.Received;

        engines.Dispose();
        endpoint.Answer();

        Assert.True(await Ended(called), "the call did not end");
        Assert.Null(await called);
    }

    [Fact]
    public async Task AnOpenAiCallInFlightAtShutdownEndsWithoutWaitingForTheEndpoint()
    {
        using var endpoint = new HoldingEndpoint();
        var engines = new InstanceAiEngines([OpenAi(endpoint)]);
        var called = Task.Run(async () => await engines.FillAsync(Question("openai"), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);
        await endpoint.Received;

        engines.Dispose();

        Assert.True(await Ended(called), "the call went on after the shutdown");
        Assert.Null(await called);
    }

    [Fact]
    public async Task AnOpenAiQuestionAfterTheShutdownAnswersNoneWithoutCallingTheEndpoint()
    {
        using var endpoint = new HoldingEndpoint();
        var engines = new InstanceAiEngines([OpenAi(endpoint)]);
        engines.Dispose();

        Assert.Null(await engines.FillAsync(Question("openai"), TestContext.Current.CancellationToken));
        Assert.False(await Task.WhenAny(endpoint.Received, Task.Delay(300, TestContext.Current.CancellationToken)) == endpoint.Received, "the endpoint was called after the shutdown");
    }

    private CopilotCliEngine Copilot()
    {
        var environment = new Dictionary<string, string> { ["PATH"] = Environment.GetEnvironmentVariable("PATH")!, ["COPILOT_HOME"] = scripts.Folder };
        return new CopilotCliEngine(new CopilotCliEngineOptions(scripts.Path("holds"), "gpt-4.1", Timeout, 1, environment), EnabledSpaces.Every(), warnings.Add);
    }

    private OpenAiCompatibleEngine OpenAi(HoldingEndpoint endpoint) =>
        new(new OpenAiEngineOptions(endpoint.Url, "gpt-4o-mini", null, Timeout, 1), EnabledSpaces.Every(), warnings.Add);

    private static AiQuestion Question(string provider) => new(new AiProvider(provider), [Price]);

    private static async Task<bool> Ended<T>(Task<T> task) => await Task.WhenAny(task, Task.Delay(HangBound, TestContext.Current.CancellationToken)) == task;

    private static async Task Marked(string marker)
    {
        var until = DateTimeOffset.UtcNow.AddSeconds(60);
        while (!File.Exists(marker))
        {
            Assert.True(DateTimeOffset.UtcNow < until, "the run never started");
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>A local endpoint that takes a request and answers it only when told to.</summary>
    private sealed class HoldingEndpoint : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly TaskCompletionSource answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal HoldingEndpoint()
        {
            using var free = new TcpListener(IPAddress.Loopback, 0);
            free.Start();
            var port = ((IPEndPoint)free.LocalEndpoint).Port;
            free.Stop();
            Url = new Uri($"http://127.0.0.1:{port}/v1");
            listener.Prefixes.Add($"http://127.0.0.1:{port}/v1/");
            listener.Start();
            Received = Serve();
        }

        internal Uri Url { get; }

        /// <summary>Ends when a request arrived.</summary>
        internal Task Received { get; }

        internal void Answer() => answer.TrySetResult();

        public void Dispose()
        {
            answer.TrySetResult();
            listener.Close();
        }

        private async Task Serve()
        {
            try
            {
                var context = await listener.GetContextAsync().ConfigureAwait(false);
                _ = Respond(context);
            }
            catch (Exception stopped) when (stopped is HttpListenerException or InvalidOperationException)
            {
                // Closed before any request.
            }
        }

        private async Task Respond(HttpListenerContext context)
        {
            try
            {
                await answer.Task.ConfigureAwait(false);
                var body = Encoding.UTF8.GetBytes("""{"model":"gpt-4o-mini","choices":[{"message":{"content":"{\"1\": 12.50}"}}]}""");
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(body).ConfigureAwait(false);
                context.Response.Close();
            }
            catch (Exception gone) when (gone is HttpListenerException or InvalidOperationException or IOException)
            {
                // The caller went away.
            }
        }
    }
}
