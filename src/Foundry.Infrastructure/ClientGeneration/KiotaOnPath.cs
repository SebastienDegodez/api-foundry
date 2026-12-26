using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The official binary of Kiota found in the PATH of the person's machine (EP-004-S02 Q4), run as an external process whose
/// exit code is read: Foundry embeds no part of Kiota. <see cref="VersionAsync"/> asks <c>kiota --version</c>, none when no
/// <c>kiota</c> is in the PATH or it does not answer a version; <see cref="GenerateAsync"/> writes the contract the catalogue
/// served in the file the plan names (<c>src/Generated/AcmePayments-2.3.0.openapi.yaml</c>), runs
/// <c>kiota generate -l &lt;language&gt; -d &lt;contract&gt; -o &lt;folder&gt; -c &lt;class&gt; -n &lt;namespace&gt; --clean-output --exclude-backward-compatible</c>
/// with the filters of the plan from the root of the repository, and removes that file; what Kiota writes, its lock
/// included, is left as it wrote it, but the log of its run (<c>.kiota.log</c>), which depends on the machine and is removed
/// (FR-405, EP-004-S04). The footprint of the repository, taken before Kiota runs and after,
/// refuses a run during which a file outside the folder of the client was created, changed or removed; a folder of the path
/// of the client that is a link is refused before Kiota runs (FR-408, EP-004-S09 Q4). Kiota never sees the person's token
/// (<see cref="BoundedProcess"/>).
/// </summary>
internal sealed class KiotaOnPath(string? path) : IInstalledClientGeneratorGateway
{
    /// <summary>What Kiota logs of its run in the folder of the client, a newer version of itself or an unreachable network: no part of the code.</summary>
    private const string RunLog = ".kiota.log";

    /// <summary>The lock Kiota writes beside the code, or alone when it wrote none.</summary>
    private const string Lock = "kiota-lock.json";

    /// <summary>Only Linux tells two paths apart by their case alone; elsewhere <c>src/generated</c> may be a <c>src/Generated</c> already there.</summary>
    private static readonly StringComparison Paths = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>The invariant culture, and no network: Kiota neither looks for a newer version of itself nor sends telemetry, as in the image.</summary>
    private static readonly Dictionary<string, string> Variables = new()
    {
        ["DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"] = "1",
        ["KIOTA_OFFLINE_ENABLED"] = "true",
        ["KIOTA_CLI_TELEMETRY_OPTOUT"] = "true",
    };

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
    /// that is the same on every machine, and removed once Kiota has run. That file never replaces one of the repository:
    /// one already there, or a link, is refused with <see cref="ContractFileTakenException"/> before anything is written,
    /// and the file is created only if it does not exist. The folders created for it and left empty are removed again.
    /// A link among the folders that lead to the client is refused first, with <see cref="ClientFolderLinkedException"/>.
    /// </summary>
    public async Task GenerateAsync(ApiClientPlanViewModel plan, string repository, CancellationToken cancellationToken)
    {
        var kiota = Executable() ?? throw new ClientGeneratorMissingException(GeneratorVersion.Of(plan.GeneratorVersion), null);
        if (LinkIn(repository, plan.Folder) is { } link)
        {
            throw new ClientFolderLinkedException(link);
        }
        var contract = Path.Combine(repository, plan.ContractFile);
        if (Taken(contract))
        {
            throw new ContractFileTakenException(plan.ContractFile);
        }
        var created = Missing(Path.GetDirectoryName(contract)!);
        Directory.CreateDirectory(Path.GetDirectoryName(contract)!);
        try
        {
            await GenerateFromAsync(kiota, plan, repository, contract, cancellationToken);
        }
        finally
        {
            RemoveEmpty(created);
        }
    }

    /// <summary>Removes each of these folders left empty, the deepest first, so that a parent emptied by it goes too.</summary>
    private static void RemoveEmpty(List<string> folders)
    {
        foreach (var folder in folders.TakeWhile(folder => !Directory.EnumerateFileSystemEntries(folder).Any()))
        {
            Directory.Delete(folder);
        }
    }

    /// <summary>Whether something is already at that place: a file, a folder, or a link, even one to nothing.</summary>
    private static bool Taken(string file) => Path.Exists(file) || IsLink(file);

    /// <summary>Whether that place is a link, to a file, to a folder or to nothing.</summary>
    private static bool IsLink(string place) => new FileInfo(place).LinkTarget is not null;

    /// <summary>The first folder of that path, from the root of the repository, that is a link: Kiota would write where it leads.</summary>
    internal static string? LinkIn(string repository, string folder)
    {
        var names = folder.Split('/');
        return Enumerable.Range(1, names.Length)
            .Select(depth => string.Join('/', names[..depth]))
            .FirstOrDefault(place => IsLink(Path.Combine(repository, place)));
    }

    /// <summary>The folders of that path that do not exist yet, the deepest first.</summary>
    private static List<string> Missing(string folder)
    {
        var missing = new List<string>();
        for (var current = folder; current is not null && !Directory.Exists(current); current = Path.GetDirectoryName(current))
        {
            missing.Add(current);
        }
        return missing;
    }

    /// <summary>Writes the contract in the file it creates, runs Kiota, then removes that file, its own.</summary>
    private static async Task GenerateFromAsync(string kiota, ApiClientPlanViewModel plan, string repository, string contract, CancellationToken cancellationToken)
    {
        var stream = Created(contract, plan.ContractFile);
        try
        {
            await using (stream)
            {
                await stream.WriteAsync(new UTF8Encoding(false).GetBytes(plan.Contract), cancellationToken);
            }
            var run = await RunWatchedAsync(kiota, plan, repository, cancellationToken);
            if (run.ExitCode != 0)
            {
                throw new ClientGenerationFailedException(run.ExitCode, run.Output);
            }
            File.Delete(Path.Combine(repository, plan.Folder, RunLog));
            RequireCode(plan, repository, run);
        }
        finally
        {
            File.Delete(contract);
        }
    }

    /// <summary>
    /// Refuses a run that wrote no code: Kiota says that it cannot read a contract, yet succeeds, writes its lock alone and
    /// removes the code that was there.
    /// </summary>
    private static void RequireCode(ApiClientPlanViewModel plan, string repository, BoundedProcess.Ended run)
    {
        var folder = Path.Combine(repository, plan.Folder);
        if (!Directory.Exists(folder) || Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).All(file => Path.GetFileName(file) == Lock))
        {
            throw new ClientGenerationFailedException(run.ExitCode, run.Output);
        }
    }

    /// <summary>
    /// Runs Kiota between two footprints of the repository: a file created, changed or removed outside the folder of the
    /// client refuses the run, named, however it ended: Kiota failed, was stopped at the end of its time or by the person.
    /// </summary>
    private static async Task<BoundedProcess.Ended> RunWatchedAsync(string kiota, ApiClientPlanViewModel plan, string repository, CancellationToken cancellationToken)
    {
        var before = RepositoryFiles.FootprintOf(repository);
        try
        {
            return await RunAsync(kiota, Arguments(plan), repository, GenerationTimeout, cancellationToken);
        }
        finally
        {
            before.RequireUnchangedOutside(RepositoryFiles.FootprintOf(repository), new RepositoryPath(plan.Folder), Paths);
        }
    }

    /// <summary>The file, created for the contract; refused when something appeared at its place meanwhile.</summary>
    private static FileStream Created(string file, string named)
    {
        try
        {
            return new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        }
        catch (IOException) when (Taken(file))
        {
            throw new ContractFileTakenException(named);
        }
    }

    /// <summary>
    /// <c>kiota generate</c> with the options of the plan alone: the language, the contract file, the folder, the class and
    /// namespace, <c>--clean-output</c> so that Kiota writes again even when its lock says nothing changed (the code may have
    /// been removed), <c>--exclude-backward-compatible</c> so that no code Kiota marks obsolete is written, and one <c>--include-path=&lt;pattern&gt;</c> / <c>--exclude-path=&lt;pattern&gt;</c> per filter, the
    /// option and its value one argument, so that a pattern is never read as an option nor a response file. The CI of an SDK
    /// repository (<c>Resources/sdk/dotnet/ci.yml</c>) gives the same options, without a filter: they change together.
    /// </summary>
    private static string[] Arguments(ApiClientPlanViewModel plan) =>
    [
        "generate", "-l", plan.Language, "-d", plan.ContractFile, "-o", plan.Folder, "-c", plan.ClassName, "-n", plan.Namespace, "--clean-output", "--exclude-backward-compatible",
        .. plan.IncludePaths.Select(pattern => "--include-path=" + pattern),
        .. plan.ExcludePaths.Select(pattern => "--exclude-path=" + pattern),
    ];

    /// <summary>The first <c>kiota</c> (<c>kiota.exe</c> on Windows) of the PATH; none when the PATH holds none.</summary>
    private string? Executable() => OperatingSystem.IsWindows() ? BoundedProcess.Find(path, "kiota.exe", "kiota") : BoundedProcess.Find(path, "kiota");

    /// <summary>
    /// Runs Kiota in the invariant culture: it sorts the code it writes in the culture it runs in, and the same contract must
    /// give the same code on every machine (FR-405), in the image, which has no ICU, as on the person's.
    /// </summary>
    private static async Task<BoundedProcess.Ended> RunAsync(string kiota, string[] arguments, string directory, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var run = await BoundedProcess.RunAsync(kiota, arguments, directory, Variables, timeout, cancellationToken);
        return run.ExitCode == BoundedProcess.NotEnded ? throw new ClientGenerationFailedException(run.ExitCode, run.Output) : run;
    }
}
