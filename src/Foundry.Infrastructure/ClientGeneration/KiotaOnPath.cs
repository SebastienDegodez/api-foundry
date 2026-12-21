using System.Diagnostics;
using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The official binary of Kiota found in the PATH of the person's machine (EP-004-S02 Q4), run as an external process whose
/// exit code is read: Foundry embeds no part of Kiota. <see cref="VersionAsync"/> asks <c>kiota --version</c>, none when no
/// <c>kiota</c> is in the PATH or it does not answer a version; <see cref="GenerateAsync"/> writes the contract the catalogue
/// served in the file the plan names (<c>src/Generated/acme-payments-2.3.0.openapi.yaml</c>), runs
/// <c>kiota generate -l &lt;language&gt; -d &lt;contract&gt; -o &lt;folder&gt; -c &lt;class&gt; -n &lt;namespace&gt; --clean-output</c>
/// with the filters of the plan from the root of the repository, and removes that file; what Kiota writes, its lock
/// included, is left as it wrote it (FR-405, EP-004-S04). The footprint of the repository, taken before Kiota runs and after,
/// refuses a run that created, changed or removed a file outside the folder of the client (FR-408, EP-004-S09 Q4).
/// </summary>
internal sealed class KiotaOnPath(string? path) : IInstalledClientGeneratorGateway
{
    private static readonly TimeSpan VersionTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan GenerationTimeout = TimeSpan.FromMinutes(5);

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

    /// <summary>
    /// Has Kiota write the client of this plan in the repository at <paramref name="repository"/>: the contract is written in
    /// the file of the plan, beside the folders of the clients, so that the lock names it by a path relative to the client
    /// that is the same on every machine, and removed once Kiota has run.
    /// </summary>
    public async Task GenerateAsync(ApiClientPlanViewModel plan, string repository, CancellationToken cancellationToken)
    {
        var kiota = Executable() ?? throw new ClientGeneratorMissingException(GeneratorVersion.Of(plan.GeneratorVersion), null);
        var contract = Path.Combine(repository, plan.ContractFile);
        var folder = Path.GetDirectoryName(contract)!;
        var created = !Directory.Exists(folder);
        Directory.CreateDirectory(folder);
        try
        {
            await File.WriteAllTextAsync(contract, plan.Contract, new UTF8Encoding(false), cancellationToken);
            var before = RepositoryFiles.FootprintOf(repository);
            var run = await RunAsync(kiota, Arguments(plan), repository, GenerationTimeout, cancellationToken);
            before.RequireUnchangedOutside(RepositoryFiles.FootprintOf(repository), plan.Folder);
            if (run.ExitCode != 0)
            {
                throw new ClientGenerationFailedException(run.ExitCode, run.Output);
            }
        }
        finally
        {
            File.Delete(contract);
            if (created && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
    }

    /// <summary>
    /// <c>kiota generate</c> with the options of the plan alone: the language, the contract file, the folder, the class and
    /// namespace, <c>--clean-output</c> so that Kiota writes again even when its lock says nothing changed (the code may have
    /// been removed), and one <c>--include-path</c> / <c>--exclude-path</c> per filter.
    /// </summary>
    private static string[] Arguments(ApiClientPlanViewModel plan) =>
    [
        "generate", "-l", plan.Language, "-d", plan.ContractFile, "-o", plan.Folder, "-c", plan.ClassName, "-n", plan.Namespace, "--clean-output",
        .. plan.IncludePaths.SelectMany(path => new[] { "--include-path", path }),
        .. plan.ExcludePaths.SelectMany(path => new[] { "--exclude-path", path }),
    ];

    /// <summary>The first <c>kiota</c> (<c>kiota.exe</c> on Windows) of the PATH; none when the PATH holds none.</summary>
    private string? Executable()
    {
        var names = OperatingSystem.IsWindows() ? new[] { "kiota.exe", "kiota" } : ["kiota"];
        return (path ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(directory => names.Select(name => Path.Combine(directory, name)))
            .FirstOrDefault(File.Exists);
    }

    private static async Task<Run> RunAsync(string kiota, string[] arguments, string directory, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(kiota)
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        arguments.ToList().ForEach(start.ArgumentList.Add);
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(timeout);
        using var process = Process.Start(start) ?? throw new ClientGenerationFailedException(-1, kiota);
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(bounded.Token);
            var errors = process.StandardError.ReadToEndAsync(bounded.Token);
            await process.WaitForExitAsync(bounded.Token);
            return new Run(process.ExitCode, await output + await errors);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            cancellationToken.ThrowIfCancellationRequested();
            throw new ClientGenerationFailedException(-1, "Kiota did not end within " + timeout);
        }
    }

    private sealed record Run(int ExitCode, string Output);
}
