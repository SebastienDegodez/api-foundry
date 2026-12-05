using System.Reflection;

namespace Foundry.Cli;

/// <summary>Command line entry point for pipelines. Commands arrive with the CLI epic.</summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args is ["--version"])
        {
            Console.Out.WriteLine(Version());
            return 0;
        }

        Console.Error.WriteLine("Usage: foundry --version");
        return 2;
    }

    private static string Version() =>
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
