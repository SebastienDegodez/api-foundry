using System.Diagnostics;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// One run of the command line in a process of its own, in an empty folder that is also its home: its exit code, all it printed
/// and every file it left, so that nothing it writes escapes a search. It has these environment variables and no other, but where .NET is.
/// </summary>
internal sealed record CliProcess(int ExitCode, string Output, string Errors, string Files)
{
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(1);
    private static readonly string[] KeptVariables = ["PATH", "DOTNET_ROOT"];

    public string Described => Errors + Output + Files;

    public static Task<CliProcess> In(IReadOnlyDictionary<string, string> variables, params string[] arguments) => Running(variables, _ => Task.CompletedTask, arguments);

    /// <summary>One run, that receives this signal (<c>INT</c>, <c>TERM</c>) once <paramref name="reached"/> is over.</summary>
    public static Task<CliProcess> Stopped(IReadOnlyDictionary<string, string> variables, string signal, Task reached, params string[] arguments) => Running(variables, async process =>
    {
        await reached.WaitAsync(Patience, TestContext.Current.CancellationToken);
        using var kill = Process.Start("kill", ["-" + signal, process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)])!;
    }, arguments);

    private static async Task<CliProcess> Running(IReadOnlyDictionary<string, string> variables, Func<Process, Task> meanwhile, string[] arguments)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-cli-process-").FullName;
        try
        {
            using var process = Started(folder, variables, arguments);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            deadline.CancelAfter(Patience);
            var (output, errors) = (process.StandardOutput.ReadToEndAsync(deadline.Token), process.StandardError.ReadToEndAsync(deadline.Token));
            await meanwhile(process);
            await process.WaitForExitAsync(deadline.Token);
            return new CliProcess(process.ExitCode, await output, await errors, string.Concat(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Select(File.ReadAllText)));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static Process Started(string folder, IReadOnlyDictionary<string, string> variables, string[] arguments)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath is { } host && Path.GetFileNameWithoutExtension(host) == "dotnet" ? host : "dotnet")
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "foundry.dll"));
        arguments.ToList().ForEach(start.ArgumentList.Add);
        var kept = KeptVariables.Select(name => (Name: name, Value: Environment.GetEnvironmentVariable(name))).Where(variable => variable.Value is not null).ToList();
        start.Environment.Clear();
        kept.ForEach(variable => start.Environment[variable.Name] = variable.Value);
        (start.Environment["HOME"], start.Environment["TMPDIR"]) = (folder, folder);
        // The diagnostics of the runtime leave a socket in the temporary folder, not a word of the command line.
        start.Environment["DOTNET_EnableDiagnostics"] = "0";
        variables.ToList().ForEach(variable => start.Environment[variable.Key] = variable.Value);
        return Process.Start(start)!;
    }
}
