using System.Collections;
using System.Runtime.InteropServices;
using System.Text;

namespace Foundry.Cli;

/// <summary>Command line entry point for pipelines (<c>foundry audit</c>; the other commands arrive with their stories).</summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        // The report is UTF-8 whatever the locale of the pipeline's shell.
        var utf8 = new UTF8Encoding(false);
        using var output = new StreamWriter(Console.OpenStandardOutput(), utf8) { AutoFlush = true };
        using var errors = new StreamWriter(Console.OpenStandardError(), utf8) { AutoFlush = true };
        // Ctrl+C cancels the token of the run instead of killing the process: the run ends with its interrupted exit code.
        using var interrupt = new CancellationTokenSource();
        ConsoleCancelEventHandler cancel = (_, press) =>
        {
            press.Cancel = true;
            interrupt.Cancel();
        };
        Console.CancelKeyPress += cancel;
        // So does SIGTERM, which a pipeline sends at its time limit.
        using var terminated = PosixSignalRegistration.Create(PosixSignal.SIGTERM, signal =>
        {
            signal.Cancel = true;
            interrupt.Cancel();
        });
        try
        {
            return await FoundryCli.RunAsync(args, output, errors, Variables(), Directory.GetCurrentDirectory(), interrupt.Token);
        }
        finally
        {
            Console.CancelKeyPress -= cancel;
        }
    }

    private static Dictionary<string, string> Variables() =>
        Environment.GetEnvironmentVariables()
            .Cast<DictionaryEntry>()
            .Where(entry => entry.Key is string && entry.Value is string)
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!, StringComparer.Ordinal);
}
