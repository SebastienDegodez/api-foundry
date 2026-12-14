using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Ai;

/// <summary>
/// GitHub Copilot CLI as the AI engine of the instance (E4.5, PRD §18): enabled when the instance names an executable it
/// can run (a path, or a bare name found on <c>PATH</c>) and a model; it answers only for the provider
/// <c>copilot-cli</c>. Each question runs the executable once as a subprocess, from an argument list and never through a
/// shell: the prompt is one argument <c>--prompt=…</c>, with <c>-s</c> (only the answer), <c>--model=…</c>, its shell and
/// write tools denied and its built-in MCP servers disabled, so that a prompt cannot make it act with the instance's
/// token. It runs in an empty working folder, deleted afterwards, its standard input closed, its errors discarded, and
/// with an environment holding only <see cref="PassedEnvironment"/>: none of the instance's other secrets, and never
/// <c>GITHUB_TOKEN</c>, often a pipeline's repository token with other rights than Copilot's. At most
/// <c>concurrentRuns</c> run at once; a question beyond them is answered nothing. Its standard output is read up to
/// <see cref="LongestOutput"/> bytes and the whole run, the process's end and the reading of its output, bounded by one
/// deadline, the timeout: beyond either bound the process and the processes it started that are still its descendants
/// are killed (<c>Kill(entireProcessTree)</c>) and nothing is answered, as for an exit code other than 0, a process that
/// cannot start or an output without one JSON object. A process that outlives its parent and holds the output open can
/// no longer be listed (.NET has no process group nor descendant listing, and a child of an ended process is not
/// its descendant any more): it never holds a run past the deadline, the output is taken as read once it stood still for
/// <see cref="Idle"/>, but it is not killed and goes on with the environment it was given. The prompt holds the gaps only
/// (operation, path, field name and schema), never a value, and the skills of the company and of the team as
/// instructions (E4.1): they never add an argument, a tool or a setting, the argument list above being fixed; neither
/// the prompt nor the output is reported.
/// </summary>
public sealed partial class CopilotCliEngine : IAiEngineGateway, IDisposable
{
    internal const int LongestOutput = 64 * 1024;
    internal const int LongestPrompt = AiPrompt.Longest;
    internal const int ConcurrentRuns = 2;

    /// <summary>The environment variables Copilot CLI needs: its path, home, token, host and proxy.</summary>
    internal static readonly IReadOnlySet<string> PassedEnvironment = new HashSet<string>(StringComparer.Ordinal)
    {
        "PATH", "HOME", "COPILOT_GITHUB_TOKEN", "GH_TOKEN", "COPILOT_HOME", "COPILOT_GH_HOST", "GH_HOST", "HTTPS_PROXY",
        "HTTP_PROXY", "NO_PROXY", "https_proxy", "http_proxy", "no_proxy", "NODE_EXTRA_CA_CERTS",
    };

    internal static readonly AiProvider Provider = new("copilot-cli");

    /// <summary>Where its token comes from, as the administrator reads it.</summary>
    internal const string Token = "COPILOT_GITHUB_TOKEN";

    /// <summary>
    /// How long the output of an ended process may stand still before it is taken as read: what it wrote is in the pipe
    /// already, and a process it left holding the pipe open never ends the read.
    /// </summary>
    private static readonly TimeSpan Idle = TimeSpan.FromSeconds(1);

    /// <summary>How long <see cref="Dispose"/> waits for the runs in flight to have killed their process.</summary>
    private static readonly TimeSpan ShutdownPatience = TimeSpan.FromSeconds(5);

    private readonly string? executable;
    private readonly string model;
    private readonly TimeSpan timeout;
    private readonly EnabledSpaces spaces;
    private readonly IReadOnlyDictionary<string, string> environment;
    private readonly Action<string> warn;
    private readonly SemaphoreSlim runs;
    private readonly int capacity;

    // Cancelled by Dispose, never disposed: a run that began just before the shutdown must still be able to link to it and
    // to release the cap, and it holds no resource (no wait handle is taken).
    private readonly CancellationTokenSource shutdown = new();

    /// <summary>The engine of this executable and model, serving every team space, with <see cref="ConcurrentRuns"/> runs at once and the instance's environment.</summary>
    public CopilotCliEngine(string? command, string? model, TimeSpan timeout)
        : this(command, model, timeout, ConcurrentRuns, null, EnabledSpaces.Every())
    {
    }

    /// <summary>
    /// The engine of this executable and model; enabled only when both are given, the executable can be run and the model
    /// is a model name. A relative executable is resolved from the current folder, not from the empty folder it runs in;
    /// a bare name is looked for on the <c>PATH</c> of the environment.
    /// </summary>
    /// <param name="command">The executable, a path or a bare name (<c>foundry.ai.copilot-cli.command</c>).</param>
    /// <param name="model">The model asked (<c>foundry.ai.copilot-cli.model</c>).</param>
    /// <param name="timeout">How long a run may take.</param>
    /// <param name="concurrentRuns">How many runs at once, at least one.</param>
    /// <param name="environment">The instance's environment, only <see cref="PassedEnvironment"/> of it reaches the process; the process's own by default.</param>
    /// <param name="spaces">The team spaces it serves.</param>
    /// <param name="warn">Told why a run gave no answer, never what was asked nor answered; a warning on the standard error by default.</param>
    public CopilotCliEngine(string? command, string? model, TimeSpan timeout, int concurrentRuns, IReadOnlyDictionary<string, string>? environment, EnabledSpaces spaces, Action<string>? warn = null)
    {
        ArgumentNullException.ThrowIfNull(spaces);
        AiTimeouts.Check(timeout, "foundry.ai.copilot-cli.timeout");
        this.environment = Passed(environment ?? CurrentEnvironment());
        executable = command is not null && model is not null && ModelName().IsMatch(model) ? Executable(command, this.environment) : null;
        this.model = model ?? string.Empty;
        this.timeout = timeout;
        this.spaces = spaces;
        this.warn = warn ?? (message => Console.Error.WriteLine("WARNING " + message));
        capacity = Math.Max(1, concurrentRuns);
        runs = new SemaphoreSlim(capacity);
    }

    /// <summary>The seam of the tests: run between the check of the shutdown and the taking of a slot, where a shutdown may race.</summary>
    internal Action? AfterShutdownCheck { get; init; }

    public IReadOnlyList<EnabledEngine> Enabled() =>
        executable is null ? [] : [new EnabledEngine(Provider, model, spaces, new EngineConnection(executable, Token))];

    /// <summary>
    /// The answer of the executable to this question, waited for here: the synchronous port stays until the contract leaf
    /// and takes the shutdown as its token, so that it is stopped by <see cref="Dispose"/> only.
    /// </summary>
    public AiAnswer? Fill(AiQuestion question) => FillAsync(question, shutdown.Token).AsTask().GetAwaiter().GetResult();

    /// <summary>
    /// The answer of the executable to this question, none for another provider, beyond the concurrent runs (without waiting)
    /// and for every failure; a run the caller cancels is cancelled, a run the shutdown stops answers none.
    /// </summary>
    public async ValueTask<AiAnswer?> FillAsync(AiQuestion question, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (cancellationToken != shutdown.Token)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        if (executable is null || !Provider.Equals(question.Provider) || shutdown.IsCancellationRequested)
        {
            return null;
        }

        AfterShutdownCheck?.Invoke();

        if (!TakeSlot())
        {
            if (shutdown.IsCancellationRequested)
            {
                return null;
            }

            warn("Copilot CLI already runs as many times as allowed: the gaps of this generation stay without AI value");
            return null;
        }

        try
        {
            // Disposed between the check above and the slot: nothing starts after Dispose returned.
            return shutdown.IsCancellationRequested ? null : await RunAsync(executable, question, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            runs.Release();
        }
    }

    /// <summary>A slot, without waiting: a shutdown that races the check takes none (the caller then answers none), never throws.</summary>
    private bool TakeSlot()
    {
        try
        {
            return runs.Wait(0, shutdown.Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>
    /// Ends the runs in flight, which answer none, and waits up to <see cref="ShutdownPatience"/> for each to have killed its
    /// process (a run frees its slot only after that), so that a host exiting right after leaves none behind; a question
    /// asked afterwards answers none. The cap is not disposed: a run ending after the shutdown still releases it.
    /// </summary>
    public void Dispose()
    {
        shutdown.Cancel();
        var waited = Stopwatch.StartNew();
        while (runs.CurrentCount < capacity && waited.Elapsed < ShutdownPatience)
        {
            Thread.Sleep(10);
        }
    }

    private async Task<AiAnswer?> RunAsync(string path, AiQuestion question, CancellationToken cancellation)
    {
        var folder = EmptyFolder();
        if (folder is null)
        {
            return null;
        }

        try
        {
            var output = await OutputAsync(path, folder, AiPrompt.Of(question), cancellation).ConfigureAwait(false);
            using var answer = output is null ? null : AiAnswerText.JsonObject(output);
            return answer is null ? null : new AiAnswer(model, AiAnswerText.Replies(answer.RootElement, question.Fields.Count));
        }
        catch (Exception failed) when (!Stores.StoreFiles.IsFatal(failed) && !(failed is OperationCanceledException && CancelledByCaller(cancellation)))
        {
            warn("Copilot CLI answered something unreadable (" + failed.GetType().Name + "): the gaps of this generation stay without AI value");
            return null;
        }
        finally
        {
            Delete(folder);
        }
    }

    private async Task<string?> OutputAsync(string path, string folder, string prompt, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo(path)
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var argument in (string[])["--prompt=" + prompt, "-s", "--model=" + model, "--deny-tool=shell", "--deny-tool=write", "--disable-builtin-mcps"])
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment.Clear();
        foreach (var (name, value) in environment)
        {
            start.Environment[name] = value;
        }

        Process process;
        try
        {
            process = Process.Start(start) ?? throw new InvalidOperationException("No process");
        }
        catch (Exception notStarted) when (notStarted is Win32Exception or InvalidOperationException or IOException)
        {
            warn("Copilot CLI could not start: the gaps of this generation stay without AI value");
            return null;
        }

        using (process)
        {
            using var reading = new CancellationTokenSource();
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(shutdown.Token, cancellation);
            deadline.CancelAfter(timeout);
            var output = new Capture(process.StandardOutput.BaseStream, deadline, reading.Token);
            _ = Discard(process.StandardError.BaseStream, reading.Token);
            try
            {
                process.StandardInput.Close();
            }
            catch (IOException)
            {
                return Failed(process, "kept its standard input open");
            }

            try
            {
                return await AnswerAsync(process, output, deadline.Token, cancellation).ConfigureAwait(false);
            }
            finally
            {
                await reading.CancelAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// How it ended: before the deadline, or killed for its time or for too long an output. The deadline bounds the wait
    /// for its end and the drain of its output alike.
    /// </summary>
    private async Task<string?> AnswerAsync(Process process, Capture output, CancellationToken deadline, CancellationToken cancellation)
    {
        try
        {
            await process.WaitForExitAsync(deadline).ConfigureAwait(false);
            await Drained(output, deadline).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            if (CancelledByCaller(cancellation))
            {
                Kill(process);
                cancellation.ThrowIfCancellationRequested();
            }

            return Failed(process, output.Length > LongestOutput ? "gave too long an answer" : shutdown.IsCancellationRequested ? "was stopped by the shutdown" : "did not answer in time");
        }

        if (process.ExitCode != 0 || output.Length > LongestOutput)
        {
            return Failed(process, "ended with exit code " + process.ExitCode + " or too long an answer");
        }

        return Encoding.UTF8.GetString(output.Bytes());
    }

    /// <summary>The output read to its end, or as far as it was written when it stood still for <see cref="Idle"/>; never past the deadline.</summary>
    private static async Task Drained(Capture output, CancellationToken deadline)
    {
        long read;
        do
        {
            read = output.Length;
            if (await Task.WhenAny(output.Done, Task.Delay(Idle, deadline)).ConfigureAwait(false) == output.Done)
            {
                return;
            }

            deadline.ThrowIfCancellationRequested();
        }
        while (output.Length != read);
    }

    /// <summary>Whether the caller, not the shutdown, cancelled the run.</summary>
    private bool CancelledByCaller(CancellationToken cancellation) => cancellation.IsCancellationRequested && !shutdown.IsCancellationRequested;

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception alreadyEnded) when (alreadyEnded is InvalidOperationException or Win32Exception)
        {
            // It ended on its own meanwhile.
        }
    }

    private string? Failed(Process process, string reason)
    {
        Kill(process);
        warn("Copilot CLI " + reason + ": the gaps of this generation stay without AI value");
        return null;
    }

    private static async Task Discard(Stream errors, CancellationToken cancellation)
    {
        var buffer = new byte[4096];
        try
        {
            while (await errors.ReadAsync(buffer, cancellation).ConfigureAwait(false) > 0)
            {
                // Its errors are discarded.
            }
        }
        catch (Exception unread) when (unread is OperationCanceledException or IOException or ObjectDisposedException)
        {
            // Ended or cancelled.
        }
    }

    private string? EmptyFolder()
    {
        try
        {
            return Directory.CreateTempSubdirectory("foundry-copilot-").FullName;
        }
        catch (Exception noFolder) when (noFolder is IOException or UnauthorizedAccessException)
        {
            warn("No working folder for Copilot CLI: the gaps of this generation stay without AI value");
            return null;
        }
    }

    private void Delete(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception undeleted) when (undeleted is IOException or UnauthorizedAccessException)
        {
            warn("The working folder of Copilot CLI could not be deleted");
        }
    }

    private static Dictionary<string, string> CurrentEnvironment() =>
        Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Where(variable => variable.Key is string && variable.Value is string)
            .ToDictionary(variable => (string)variable.Key, variable => (string)variable.Value!, StringComparer.Ordinal);

    /// <summary>Only the variables Copilot CLI needs: its path, home, token, host and proxy.</summary>
    private static Dictionary<string, string> Passed(IReadOnlyDictionary<string, string> environment) =>
        environment.Where(variable => PassedEnvironment.Contains(variable.Key)).ToDictionary(variable => variable.Key, variable => variable.Value, StringComparer.Ordinal);

    /// <summary>The executable to run, when it can be run: a path as it is, made absolute; a bare name, the first one on the <c>PATH</c>.</summary>
    private static string? Executable(string command, IReadOnlyDictionary<string, string> environment)
    {
        if (command.Length == 0)
        {
            return null;
        }

        if (Path.IsPathRooted(command) || command.Contains(Path.DirectorySeparatorChar, StringComparison.Ordinal) || command.Contains(Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
        {
            return Path.GetFullPath(command) is var path && CanRun(path) ? path : null;
        }

        return environment.GetValueOrDefault("PATH", string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(folder => Combined(folder, command))
            .OfType<string>()
            .FirstOrDefault(CanRun) is { } found ? Path.GetFullPath(found) : null;
    }

    private static string? Combined(string folder, string command)
    {
        try
        {
            return Path.Combine(folder, command);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Whether this is a file the instance can run: any execute permission on Unix, any file elsewhere.</summary>
    private static bool CanRun(string path)
    {
        try
        {
            return File.Exists(path)
                && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(path) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._:-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex ModelName();

    /// <summary>The standard output of a run, read up to one byte beyond <see cref="LongestOutput"/>, in the background.</summary>
    private sealed class Capture
    {
        private readonly System.Buffers.ArrayBufferWriter<byte> read = new();
        private readonly Lock gate = new();

        private readonly CancellationTokenSource deadline;

        internal Capture(Stream output, CancellationTokenSource deadline, CancellationToken cancellation)
        {
            this.deadline = deadline;
            Done = ReadAsync(output, cancellation);
        }

        /// <summary>Ends when the output does, or when it went beyond its bound, or was cancelled.</summary>
        internal Task Done { get; }

        internal long Length
        {
            get
            {
                lock (gate)
                {
                    return read.WrittenCount;
                }
            }
        }

        internal byte[] Bytes()
        {
            lock (gate)
            {
                return read.WrittenSpan.ToArray();
            }
        }

        private async Task ReadAsync(Stream output, CancellationToken cancellation)
        {
            var buffer = new byte[8192];
            try
            {
                while (Length <= LongestOutput)
                {
                    var count = await output.ReadAsync(buffer, cancellation).ConfigureAwait(false);
                    if (count == 0)
                    {
                        return;
                    }

                    lock (gate)
                    {
                        System.Buffers.BuffersExtensions.Write(read, buffer.AsSpan(0, count));
                    }

                    if (Length > LongestOutput)
                    {
                        await deadline.CancelAsync().ConfigureAwait(false);
                    }
                }
            }
            catch (Exception unread) when (unread is OperationCanceledException or IOException or ObjectDisposedException)
            {
                // Ended or cancelled: what was read stays.
            }
        }
    }
}
