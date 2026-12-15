using System.Diagnostics;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>
/// The key file of the OpenAI-compatible engine (E4.5) is read only when it is a regular file: a named pipe opened for
/// reading waits for a writer in <c>open(2)</c>, and a writer that never closes holds a read for ever, so such a path must
/// neither stop a start from ending nor hold a call slot. The pipes are made with <c>/usr/bin/mkfifo</c> (Unix only), and
/// every wait is bounded by a wide hang bound, never by the wall clock of a fast machine.
/// </summary>
[Collection(AiTimingGroup.Name)]
public sealed class OpenAiKeyFileTests : IDisposable
{
    private static readonly TimeSpan HangBound = TimeSpan.FromSeconds(30);
    private static readonly EnabledSpaces Payments = EnabledSpaces.Only([new TeamSpaceId("payments-team")]);
    private static readonly AiQuestion Price = new(new AiProvider("openai"), [new AskedField("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}")]);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-openai-key-").FullName;
    private readonly List<Process> holders = [];
    private readonly List<string> pipes = [];

    public void Dispose()
    {
        foreach (var holder in holders)
        {
            if (!holder.HasExited)
            {
                holder.Kill();
            }

            holder.Dispose();
        }

        foreach (var pipe in pipes)
        {
            Release(pipe);
        }

        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task APipeAsKeyFileDoesNotStopTheStartFromEnding()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        var pipe = Pipe();

        var started = Task.Run(() => Assert.Throws<ArgumentException>(() => Engine(pipe)), TestContext.Current.CancellationToken);

        Assert.True(await Ended(started), "the start is waiting for a writer of the pipe");
        Release(pipe);
        Assert.Contains("foundry.ai.openai.key-path", (await started).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AKeyFileTurnedIntoAPipeSinceTheStartIsNoAnswerAndHoldsNoSlot()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        var key = Key("sk-test");
        using var engine = Engine(key);
        File.Delete(key);
        Mkfifo(key);

        var called = Task.Run(async () => await engine.FillAsync(Price, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

        Assert.True(await Ended(called), "the call is waiting for a writer of the pipe");
        Release(key);
        Assert.Null(await called);
        Assert.Null(await Task.Run(async () => await engine.FillAsync(Price, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task APipeAWriterNeverClosesIsNoKeyAndHoldsNoCall()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        var key = Key("sk-test");
        using var engine = Engine(key);
        File.Delete(key);
        Mkfifo(key);
        HoldOpen(key);

        var called = Task.Run(async () => await engine.FillAsync(Price, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

        Assert.True(await Ended(called), "the call is waiting for the writer of the pipe to write or close");
        Assert.Null(await called);
    }

    [Fact]
    public async Task ALinkToAPipeAsKeyFileDoesNotStopTheStartFromEnding()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        var link = Path.Combine(folder, "key-link");
        File.CreateSymbolicLink(link, Pipe());

        var started = Task.Run(() => Assert.Throws<ArgumentException>(() => Engine(link)), TestContext.Current.CancellationToken);

        Assert.True(await Ended(started), "the start is waiting for a writer of the pipe the key links to");
    }

    [Fact]
    public async Task AKeyFileTurnedIntoALinkToAPipeSinceTheStartIsNoAnswer()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A named pipe is a Unix file");
        var key = Key("sk-test");
        using var engine = Engine(key);
        File.Delete(key);
        File.CreateSymbolicLink(key, Pipe());

        var called = Task.Run(async () => await engine.FillAsync(Price, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

        Assert.True(await Ended(called), "the call is waiting for a writer of the pipe the key links to");
        Assert.Null(await called);
    }

    [Fact]
    public async Task AKeyFileHungOnAMountCostsOneReadNotOnePerCall()
    {
        using var hung = new ManualResetEventSlim();
        var reads = 0;
        string? Reader(string file, Action<string> warn)
        {
            if (Interlocked.Increment(ref reads) == 1)
            {
                return "sk-test"; // the first call
            }

            hung.Wait(HangBound);
            return "sk-test";
        }

        using var engine = new OpenAiCompatibleEngine(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", Key("sk-test"), TimeSpan.FromSeconds(1), 1), Payments, _ => { }, Reader);

        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        Assert.Null(await engine.FillAsync(Price, TestContext.Current.CancellationToken));
        hung.Set();

        // The first call's read, and at most one for the two calls after it (a busy pool may not have begun it yet).
        Assert.InRange(Volatile.Read(ref reads), 1, 2);
    }

    [Fact]
    public void AFolderAsKeyFileStopsTheStart()
    {
        var directory = Directory.CreateDirectory(Path.Combine(folder, "key")).FullName;

        Assert.Throws<ArgumentException>(() => Engine(directory));
    }

    [Fact]
    public void AKeyFileReachedThroughALinkIsStillRead()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Symbolic links need a privilege on Windows");
        var target = Key("sk-test");
        var link = Path.Combine(folder, "key-link");
        File.CreateSymbolicLink(link, target);

        using var engine = Engine(link);

        Assert.Single(engine.Enabled());
    }

    private static OpenAiCompatibleEngine Engine(string keyFile) =>
        new(new OpenAiEngineOptions(new Uri("http://localhost:1/v1"), "gpt-4o-mini", keyFile, TimeSpan.FromSeconds(5), 1), Payments, _ => { });

    private static async Task<bool> Ended(Task task) => await Task.WhenAny(task, Task.Delay(HangBound, TestContext.Current.CancellationToken)) == task;

    private string Key(string text)
    {
        var file = Path.Combine(folder, "key-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(file, text);
        return file;
    }

    private string Pipe()
    {
        var pipe = Path.Combine(folder, "pipe-" + Guid.NewGuid().ToString("N"));
        Mkfifo(pipe);
        return pipe;
    }

    private void Mkfifo(string pipe)
    {
        using var made = Process.Start(new ProcessStartInfo("/usr/bin/mkfifo", [pipe]) { UseShellExecute = false })!;
        made.WaitForExit();
        Assert.Equal(0, made.ExitCode);
        pipes.Add(pipe);
    }

    /// <summary>A process that holds the pipe open for writing without writing: a reader of it waits for ever.</summary>
    private void HoldOpen(string pipe)
    {
        var holder = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", "exec 3<>\"$0\"; : > \"$0.held\"; exec sleep 120", pipe]) { UseShellExecute = false })!;
        holders.Add(holder);
        // The holder says it holds the pipe.
        var until = DateTime.UtcNow + HangBound;
        while (!File.Exists(pipe + ".held") && DateTime.UtcNow < until)
        {
            Thread.Sleep(10);
        }

        Assert.True(File.Exists(pipe + ".held"), "the holder never opened the pipe");
    }

    /// <summary>Opens the pipe for writing and closes it at once: a reader waiting for a writer, or for the end of the data, is let go.</summary>
    private static void Release(string pipe)
    {
        if (!File.Exists(pipe))
        {
            return;
        }

        using var released = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", "exec 3<>\"$0\"", pipe]) { UseShellExecute = false })!;
        released.WaitForExit();
    }
}
