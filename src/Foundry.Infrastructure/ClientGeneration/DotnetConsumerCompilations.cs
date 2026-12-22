using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IConsumerCompilationsGateway"/> (FR-505): the Kiota and the .NET SDK of this PATH, on a copy of the
/// repository at <paramref name="folder"/>, which is only read (<see cref="MigrationWorkspace"/>). Kiota writes the client of the
/// version aimed at; dotnet restores the projects that use the client, compiles them against the client of the repository, then
/// against the new one (<see cref="KiotaMigration"/>), and its reports are read (<see cref="CompilerObservations"/>). Building
/// evaluates the consumer's own projects, as their own build does; it stops at the compiler, and nothing it compiles is run.
/// </summary>
internal sealed class DotnetConsumerCompilations(string? path, string folder) : IConsumerCompilationsGateway
{
    private static readonly TimeSpan RestoreTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CompilationTimeout = TimeSpan.FromMinutes(10);

    /// <summary>No process of a build outlives it, holding a file of the workspace.</summary>
    private static readonly Dictionary<string, string> Alone = new() { ["MSBUILDDISABLENODEREUSE"] = "1", ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["DOTNET_NOLOGO"] = "1" };

    public async Task<MigrationCompilation> CompileAsync(ApiClientPlanViewModel plan, ClassifiedChanges breaking, CancellationToken cancellationToken)
    {
        var dotnet = (OperatingSystem.IsWindows() ? BoundedProcess.Find(path, "dotnet.exe") : BoundedProcess.Find(path, "dotnet")) ?? throw new DotnetMissingException();
        var repository = MigrationWorkspace.RepositoryOf(folder);
        using var workspace = MigrationWorkspace.For(repository);
        await new KiotaOnPath(path).GenerateAsync(plan, workspace.Client, cancellationToken);
        workspace.Copy(repository, cancellationToken);
        var copied = Path.GetFullPath(Path.Combine(workspace.Repository, Path.GetRelativePath(repository, Path.GetFullPath(folder))));
        var client = Path.Combine(copied, plan.Folder.Replace('/', Path.DirectorySeparatorChar));
        var build = new Build(dotnet, workspace, copied, client, ConsumerProjects.Of(workspace.Repository, client));
        if (build.Projects.Count == 0)
        {
            throw new ConsumerProjectMissingException(plan.Folder);
        }

        await RestoreAsync(build, cancellationToken);
        var current = await CompileAsync(build, "before", cancellationToken);
        var migration = new KiotaMigration(await KiotaCode.ReadAsync(client, cancellationToken), await KiotaCode.ReadAsync(Path.Combine(workspace.Client, plan.Folder), cancellationToken));
        Replace(client, migration.Files(breaking));
        var target = await CompileAsync(build, "after", cancellationToken);
        return new MigrationCompilation(new CompilerRuns(current, target), new ChangeTraces(breaking.Select(migration.TraceOf)));
    }

    private static async Task RestoreAsync(Build build, CancellationToken cancellationToken)
    {
        foreach (var project in build.Projects)
        {
            var run = await RunAsync(build, ["restore", project, "-v:q", "-p:NuGetAudit=false", "-p:TreatWarningsAsErrors=false"], RestoreTimeout, cancellationToken);
            if (run.ExitCode != 0)
            {
                throw Failed(build, run.Output);
            }
        }
    }

    /// <summary>
    /// Compiles each project, whatever becomes of the others, and reads what the compiler reported. The witness is written again
    /// first, so that no project is skipped as already up to date. A run that never reached the compiler with the client is the
    /// failure of a build, told with what it wrote.
    /// </summary>
    private static async Task<CompilerRun> CompileAsync(Build build, string name, CancellationToken cancellationToken)
    {
        var (workspace, observations) = (build.Workspace, build.Workspace.Folder(name));
        var witness = workspace.Written("FoundryWitness.cs", Resource("Witness.txt"));
        var targets = workspace.Written("Foundry.Migration.targets", Resource("Foundry.Migration.targets"));
        var crossTargeting = workspace.Written("Foundry.Migration.CrossTargeting.targets", Resource("Foundry.Migration.CrossTargeting.targets"));
        var output = string.Empty;
        foreach (var project in build.Projects)
        {
            var run = await RunAsync(build,
            [
                "msbuild", project, "-t:FoundryMigration", "-v:q", "-nologo", "-nodeReuse:false", "-p:UseSharedCompilation=false",
                "-p:CustomAfterMicrosoftCommonTargets=" + targets, "-p:CustomAfterMicrosoftCommonCrossTargetingTargets=" + crossTargeting,
                "-p:FoundryObservations=" + observations, "-p:FoundryWitness=" + witness,
            ], CompilationTimeout, cancellationToken);
            output += run.ExitCode == 0 ? string.Empty : run.Output;
        }

        var observed = new CompilerObservations(observations, build.Folder, build.Client, witness);
        if (!observed.HoldTheClient())
        {
            throw output.Length > 0 ? Failed(build, output) : new ConsumerProjectMissingException(PathIn(build, build.Client));
        }
        return observed.Run(build.Projects);
    }

    private static void Replace(string client, Dictionary<string, string> files)
    {
        Directory.Delete(client, recursive: true);
        foreach (var (file, text) in files)
        {
            var target = Path.Combine(client, file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, text);
        }
    }

    /// <summary>Runs dotnet in the copy of the folder the command runs in, where its <c>global.json</c> is found; one that did not end is a failure.</summary>
    private static async Task<BoundedProcess.Ended> RunAsync(Build build, string[] arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var run = await BoundedProcess.RunAsync(build.Dotnet, arguments, build.Folder, Alone, timeout, cancellationToken);
        return run.ExitCode == BoundedProcess.NotEnded ? throw Failed(build, run.Output) : run;
    }

    /// <summary>The failure of a build, its places given in the repository, not in its copy.</summary>
    private static ConsumerBuildFailedException Failed(Build build, string output) => new(output.Replace(build.Folder + Path.DirectorySeparatorChar, string.Empty, StringComparison.Ordinal).Trim());

    private static string PathIn(Build build, string place) => Path.GetRelativePath(build.Folder, place).Replace('\\', '/');

    private static string Resource(string name)
    {
        using var reader = new StreamReader(typeof(DotnetConsumerCompilations).Assembly.GetManifestResourceStream("migration/" + name)
            ?? throw new InvalidOperationException("Missing resource " + name));
        return reader.ReadToEnd();
    }

    /// <summary>What is built: by which dotnet, in which workspace; the copies of the folder the command runs in and of the client; the projects.</summary>
    private sealed record Build(string Dotnet, MigrationWorkspace Workspace, string Folder, string Client, IReadOnlyList<string> Projects);
}
