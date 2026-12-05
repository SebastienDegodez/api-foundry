using System.Collections;
using System.Text;

namespace Foundry.Cli;

/// <summary>Command line entry point for pipelines (<c>foundry audit</c>; the other commands arrive with their stories).</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        // The report is UTF-8 whatever the locale of the pipeline's shell.
        var utf8 = new UTF8Encoding(false);
        using var output = new StreamWriter(Console.OpenStandardOutput(), utf8) { AutoFlush = true };
        using var errors = new StreamWriter(Console.OpenStandardError(), utf8) { AutoFlush = true };
        return FoundryCli.Run(args, output, errors, Variables(), Directory.GetCurrentDirectory());
    }

    private static Dictionary<string, string> Variables() =>
        Environment.GetEnvironmentVariables()
            .Cast<DictionaryEntry>()
            .Where(entry => entry.Key is string && entry.Value is string)
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!, StringComparer.Ordinal);
}
