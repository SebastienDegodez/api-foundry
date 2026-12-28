using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The official binary of Kiota found in a PATH (EP-004-S02 Q4), run as an external process whose exit code is read: the
/// server reads the contracts of others, so Kiota stays out of its process. <see cref="VersionAsync"/> asks
/// <c>kiota --version</c>, none when no <c>kiota</c> is in the PATH or it does not answer a version; <see cref="RunAsync"/>
/// runs <c>kiota generate -l &lt;language&gt; -d &lt;contract&gt; -o &lt;folder&gt; -c &lt;class&gt; -n &lt;namespace&gt; --clean-output --exclude-backward-compatible</c>
/// with the filters from the root of the repository. Kiota never sees the person's token (<see cref="BoundedProcess"/>).
/// </summary>
internal sealed class KiotaOnPath(string? path) : IClientGeneratorGateway
{
    /// <summary>The invariant culture, and no network: Kiota neither looks for a newer version of itself nor sends telemetry, as in the image.</summary>
    private static readonly Dictionary<string, string> Variables = new()
    {
        ["DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"] = "1",
        ["KIOTA_OFFLINE_ENABLED"] = "true",
        ["KIOTA_CLI_TELEMETRY_OPTOUT"] = "true",
    };

    private static readonly TimeSpan VersionTimeout = TimeSpan.FromSeconds(30);

    public async Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken)
    {
        if (Executable() is not { } kiota)
        {
            return null;
        }
        var run = await RunAsync(kiota, ["--version"], Directory.GetCurrentDirectory(), VersionTimeout, cancellationToken);
        var line = run.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
        return run.ExitCode == 0 && !string.IsNullOrWhiteSpace(line) ? GeneratorVersion.Of(line) : null;
    }

    public async Task<ClientGeneratorRun> RunAsync(ClientGeneratorSettings settings, string repository, CancellationToken cancellationToken)
    {
        var kiota = Executable() ?? throw new ClientGeneratorMissingException(settings.Version, null);
        var run = await RunAsync(kiota, Arguments(settings), repository, ClientGeneratorSettings.Timeout, cancellationToken);
        if (run.ExitCode == 0 && settings.Language == ClientLanguage.Python.Value)
        {
            await PythonFutureImport.LeadAsync(Path.Combine(repository, settings.Folder), cancellationToken);
        }

        return run;
    }

    /// <summary>
    /// The settings as the options of <c>kiota generate</c>: one <c>--include-path=&lt;pattern&gt;</c> / <c>--exclude-path=&lt;pattern&gt;</c>
    /// per filter, the option and its value one argument, so that a pattern is never read as an option nor a response file.
    /// </summary>
    private static string[] Arguments(ClientGeneratorSettings settings) =>
    [
        "generate", "-l", settings.Language, "-d", settings.Contract, "-o", settings.Folder, "-c", settings.ClassName, "-n", settings.Namespace,
        .. ClientGeneratorSettings.CleanOutput ? new[] { "--clean-output" } : [],
        .. ClientGeneratorSettings.ExcludeBackwardCompatible ? new[] { "--exclude-backward-compatible" } : [],
        .. settings.IncludePaths.Select(pattern => "--include-path=" + pattern),
        .. settings.ExcludePaths.Select(pattern => "--exclude-path=" + pattern),
    ];

    /// <summary>The first <c>kiota</c> (<c>kiota.exe</c> on Windows) of the PATH; none when the PATH holds none.</summary>
    private string? Executable() => OperatingSystem.IsWindows() ? BoundedProcess.Find(path, "kiota.exe", "kiota") : BoundedProcess.Find(path, "kiota");

    /// <summary>
    /// Runs Kiota in the invariant culture: it sorts the code it writes in the culture it runs in, and the same contract must
    /// give the same code on every machine (FR-405), in the image, which has no ICU, as on the person's.
    /// </summary>
    private static async Task<ClientGeneratorRun> RunAsync(string kiota, string[] arguments, string directory, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var run = await BoundedProcess.RunAsync(kiota, arguments, directory, Variables, timeout, cancellationToken);
        return run.ExitCode == BoundedProcess.NotEnded ? throw new ClientGenerationFailedException(run.ExitCode, run.Output) : new ClientGeneratorRun(run.ExitCode, run.Output);
    }
}
