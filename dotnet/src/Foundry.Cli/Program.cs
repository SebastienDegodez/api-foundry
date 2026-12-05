using System.Reflection;

namespace Foundry.Cli;

/// <summary>Command line entry point for pipelines. <c>--version</c> and <c>audit</c> so far; the other commands arrive with the CLI epic.</summary>
public static class Program
{
    private const string Usage = "Usage: foundry --version | audit --contract <file> [--sarif <file>] [--language fr|en]";

    public static int Main(string[] args)
    {
        if (args is ["--version"])
        {
            Console.Out.WriteLine(Version());
            return 0;
        }
        if (args is ["audit", .. var options])
        {
            return AuditCommand.Run(options, Console.Out, Console.Error, Environment.CurrentDirectory);
        }

        Console.Error.WriteLine(Usage);
        return 2;
    }

    private static string Version() =>
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
