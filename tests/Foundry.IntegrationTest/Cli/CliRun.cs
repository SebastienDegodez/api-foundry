using Foundry.Cli;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// One run of the command line in the test's process, through the same entry point as <c>Main</c>: its exit code and what
/// it printed on its standard and error outputs.
/// </summary>
internal sealed record CliRun(int ExitCode, string Output, string Errors)
{
    /// <summary>Where the reference contracts and the golden outputs are copied: the working directory of the runs that read them.</summary>
    public static string Workspace { get; } = Path.Combine(AppContext.BaseDirectory, "Cli");

    /// <summary>Runs <c>foundry &lt;arguments&gt;</c> in the workspace, in English.</summary>
    public static CliRun Of(params string[] arguments) => In(English, arguments);

    /// <summary>Runs <c>foundry &lt;arguments&gt;</c> in the workspace with these environment variables.</summary>
    public static CliRun In(IReadOnlyDictionary<string, string> variables, params string[] arguments) =>
        In(Workspace, variables, arguments);

    /// <summary>Runs <c>foundry &lt;arguments&gt;</c> in this working directory with these environment variables.</summary>
    public static CliRun In(string workingDirectory, IReadOnlyDictionary<string, string> variables, params string[] arguments)
    {
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var exitCode = FoundryCli.Run(arguments, output, errors, variables, workingDirectory, CancellationToken.None);
        return new CliRun(exitCode, output.ToString(), errors.ToString());
    }

    public static IReadOnlyDictionary<string, string> English { get; } = new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8" };

    public static IReadOnlyDictionary<string, string> French { get; } = new Dictionary<string, string> { ["LANG"] = "fr_FR.UTF-8" };

    public string Described => Errors + Output;
}
