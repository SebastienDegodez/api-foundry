using System.Globalization;
using System.Text;
using System.Text.Json;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IConsumerCompilationsGateway"/> (FR-505): the Kiota and the .NET SDK of this PATH, on a copy of the
/// repository at <paramref name="folder"/>, which is only read (<see cref="MigrationWorkspace"/>). Kiota writes the client of the
/// version aimed at; MSBuild describes the projects (<see cref="ConsumerProjects"/>), and one whose build would leave the copy is
/// refused before anything is built; dotnet restores those that use the client, compiles them against the client of the
/// repository, then against the new one (<see cref="KiotaMigration"/>), and its reports are read
/// (<see cref="CompilerObservations"/>); the second time, the generator of Foundry (<c>Foundry.MigrationFixes</c>) also tells what
/// the published guides make of the calls touched, which is compiled in its turn before it is proposed. Building runs what the consumer's own build runs up to the compiler, and nothing it
/// compiles. The footprint of the repository, taken before and after, refuses an analysis during which it changed.
/// </summary>
internal sealed class DotnetConsumerCompilations(string? path, string folder) : IConsumerCompilationsGateway
{
    private const string Resources = "migration/";
    private const string Added = "added";
    private const string Fixes = "fixes/Foundry.MigrationFixes.dll";

    /// <summary>How many times the code is compiled with fixes, fewer each time, before none is proposed.</summary>
    private const int Trials = 3;

    private static readonly TimeSpan EvaluationTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RestoreTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CompilationTimeout = TimeSpan.FromMinutes(10);

    private static readonly string[] Solutions = ["*.sln", "*.slnx"];

    /// <summary>The folders an editor writes in for itself, whatever Foundry does.</summary>
    private static readonly string[] OfEditors = [".vs", ".idea"];

    /// <summary>No process of a build outlives it, holding a file of the workspace.</summary>
    private static readonly Dictionary<string, string> Alone = new() { ["MSBUILDDISABLENODEREUSE"] = "1", ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["DOTNET_NOLOGO"] = "1" };

    public async Task<MigrationAnalysis> CompileAsync(ApiClientPlanViewModel plan, ClassifiedChanges breaking, CancellationToken cancellationToken)
    {
        var dotnet = (OperatingSystem.IsWindows() ? BoundedProcess.Find(path, "dotnet.exe") : BoundedProcess.Find(path, "dotnet")) ?? throw new DotnetMissingException();
        var repository = MigrationWorkspace.RepositoryOf(folder);
        var before = RepositoryFiles.FootprintOf(repository);
        try
        {
            using var workspace = MigrationWorkspace.For(repository, MigrationWorkspace.Place);
            var copied = Path.GetFullPath(Path.Combine(workspace.Repository, Path.GetRelativePath(repository, Path.GetFullPath(folder))));
            var build = new Build(dotnet, workspace, repository, copied, Path.Combine(copied, plan.Folder.Replace('/', Path.DirectorySeparatorChar)), Imports(workspace));
            return await CompileAsync(build, plan, breaking, cancellationToken);
        }
        finally
        {
            RequireUnchanged(before.ChangedIn(RepositoryFiles.FootprintOf(repository)));
        }
    }

    private static void RequireUnchanged(IEnumerable<RepositoryPath> changed)
    {
        var files = changed.Where(file => !file.Value.Split('/').Any(OfEditors.Contains)).ToList();
        if (files.Count > 0)
        {
            throw new RepositoryChangedException(files);
        }
    }

    private async Task<MigrationAnalysis> CompileAsync(Build build, ApiClientPlanViewModel plan, ClassifiedChanges breaking, CancellationToken cancellationToken)
    {
        await new KiotaOnPath(path).GenerateAsync(plan, build.Workspace.Client, cancellationToken);
        var closed = build.Workspace.Copy(build.Repository, cancellationToken);
        build = build with { Solution = SolutionIn(build.Workspace.Repository) };
        var (projects, output) = await DescribedAsync(build, cancellationToken);
        var used = projects.Using(build.Client);
        if (used.Count == 0)
        {
            throw output.Length > 0 ? Failed(build, output) : new ConsumerProjectMissingException(plan.Folder);
        }
        projects.RequireInCopy(used, build.Folder);
        await RestoreAsync(build, used.Where(project => project.IsInCSharp), cancellationToken);

        var observed = await CompileAsync(build, used, "before", cancellationToken);
        var unread = closed.Select(place => InCopy(build, place))
            .Concat(projects.Unread().Select(project => project.File))
            .Concat(await NotGivenAsync(build, used, observed, cancellationToken))
            .Select(place => UnreadPlace.Whole(new RepositoryPath(PathIn(build, place))));
        var current = observed.Run(used);

        var migration = new KiotaMigration(await KiotaCode.ReadAsync(build.Client, cancellationToken), await KiotaCode.ReadAsync(Path.Combine(build.Workspace.Client, plan.Folder), cancellationToken));
        Replace(build.Client, migration.Files(breaking));
        var asked = breaking.Where(change => breaking.Guides.Of(change)?.Transform() == true && migration.MemberOf(change) is not null).ToList();
        var after = await CompileAsync(asked.Count == 0 ? build : build with { Asked = AskedFile(build, asked, breaking.Guides, migration) }, used, "after", cancellationToken);
        var compiled = new MigrationCompilation(new CompilerRuns(current with { Unread = current.Unread.Union(unread).ToValueList() }, after.Run(used)), new ChangeTraces(breaking.Select(migration.TraceOf)));
        var calls = compiled.TouchedCalls();
        var fixes = CallFixes.Of(calls, breaking.Guides, after.Fixes(asked), new ConsumerFiles(build.Folder, folder).Read(calls.Select(call => call.Line.File)));
        return new MigrationAnalysis(compiled, await ProvenAsync(build, used, fixes, compiled.Runs, cancellationToken));
    }

    /// <summary>
    /// The fixes this compiler accepts: made in the copy, whose code is compiled again against the client of the version aimed at.
    /// Those it refuses are taken away and the others compiled again, a few times at most; then none is proposed.
    /// </summary>
    private async Task<CallFixes> ProvenAsync(Build build, IReadOnlyList<ConsumerProject> projects, CallFixes fixes, CompilerRuns runs, CancellationToken cancellationToken)
    {
        var copy = new ConsumerFiles(build.Folder, folder);
        for (var trial = 0; trial < Trials && fixes.Count() > 0; trial++)
        {
            var files = fixes.Files();
            files.ToList().ForEach(file => copy.Write(file.Read.Path, file.Text));
            var made = (await CompileAsync(build, projects, "fixed-" + trial.ToString(CultureInfo.InvariantCulture), cancellationToken)).Run(projects);
            var accepted = fixes.Accepted(runs, made);
            if (accepted.Count() == fixes.Count())
            {
                return fixes;
            }
            files.ToList().ForEach(file => copy.Write(file.Read.Path, file.Read.Text));
            fixes = accepted;
        }
        return fixes.Refused();
    }

    /// <summary>
    /// What the generator of Foundry is asked, beside it: a line per change, its rank, the member of the client it changes and the
    /// calls of its guide, in Base64, as they are text written by others.
    /// </summary>
    private static string AskedFile(Build build, IReadOnlyList<ClassifiedChange> asked, PublishedGuides guides, KiotaMigration migration)
    {
        using var generator = typeof(DotnetConsumerCompilations).Assembly.GetManifestResourceStream(Resources + Fixes) ?? throw new InvalidOperationException("Missing resource " + Fixes);
        using (var file = File.Create(build.Workspace.Written(Fixes, string.Empty)))
        {
            generator.CopyTo(file);
        }
        return build.Workspace.Written("foundry-migration.asked", string.Join('\n', asked.Select((change, rank) =>
        {
            var ((type, member), (before, after)) = (migration.MemberOf(change)!.Value, guides.Of(change)!);
            return string.Join('\t', rank.ToString(CultureInfo.InvariantCulture), type, member, Encoded(before), Encoded(after));
        })));
    }

    private static string Encoded(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    /// <summary>The projects of the copy, as MSBuild evaluates them, and what it wrote of those it could not.</summary>
    private static async Task<(ConsumerProjects Projects, string Output)> DescribedAsync(Build build, CancellationToken cancellationToken)
    {
        var descriptions = build.Workspace.Folder("projects");
        var run = await MsBuildAsync(build, build.Workspace.Written("Foundry.Migration.proj", Resource("Foundry.Migration.proj")), "FoundryDescribe",
            ["-p:FoundryRepository=" + build.Workspace.Repository, "-p:FoundryDescriptions=" + descriptions], EvaluationTimeout, cancellationToken);
        return (new ConsumerProjects(descriptions, build.Workspace.Repository, build.Repository), run.ExitCode == 0 ? string.Empty : run.Output);
    }

    private static async Task RestoreAsync(Build build, IEnumerable<ConsumerProject> projects, CancellationToken cancellationToken)
    {
        foreach (var project in projects)
        {
            var run = await RunAsync(build, ["restore", project.File, "-v:q", "-p:NuGetAudit=false", "-p:TreatWarningsAsErrors=false", .. InSolution(build.Workspace.Repository, build)], RestoreTimeout, cancellationToken);
            if (run.ExitCode != 0)
            {
                throw Failed(build, run.Output);
            }
        }
    }

    /// <summary>
    /// Compiles each project, whatever becomes of the others, and reads what the compiler reported. The files of Foundry are
    /// written again first, so that no project is skipped as already up to date. A run that never reached the compiler with the
    /// client is the failure of a build, told with what it wrote. A project in another language is not compiled, only told.
    /// </summary>
    private static async Task<CompilerObservations> CompileAsync(Build build, IReadOnlyList<ConsumerProject> projects, string name, CancellationToken cancellationToken)
    {
        var observations = build.Workspace.Folder(name);
        var added = AddedFiles(build);
        var output = string.Empty;
        foreach (var project in projects.Where(project => project.IsInCSharp))
        {
            var run = await MsBuildAsync(build, project.File, "FoundryMigration", ["-p:FoundryObservations=" + observations, "-p:FoundryAdded=" + added, .. build.Asked is { } asked ? ["-p:FoundryAsked=" + asked] : Array.Empty<string>()], CompilationTimeout, cancellationToken);
            output += run.ExitCode == 0 ? string.Empty : run.Output;
        }

        var observed = new CompilerObservations(observations, build.Folder, build.Client, added);
        if (!observed.HoldTheClient())
        {
            throw output.Length > 0 ? Failed(build, output) : new ConsumerProjectMissingException(PathIn(build, build.Client));
        }
        return observed;
    }

    /// <summary>
    /// The files the projects compile in the repository and that the compiler was not given in the copy, as those out of the
    /// repository: MSBuild evaluates each project where it is for that, which runs none of its targets and writes nothing.
    /// Answers their place in the copy, or the project itself when it cannot be evaluated there.
    /// </summary>
    private static async Task<IReadOnlyList<string>> NotGivenAsync(Build build, IEnumerable<ConsumerProject> projects, CompilerObservations observed, CancellationToken cancellationToken)
    {
        var missing = new List<string>();
        foreach (var (project, framework) in projects.SelectMany(project => project.Frameworks.Select(framework => (project, framework))))
        {
            if (observed.FilesOf(project, framework) is not { Count: > 0 } given)
            {
                continue; // told as not compiled
            }
            var own = Path.Combine(build.Repository, Path.GetRelativePath(build.Workspace.Repository, project.File));
            string[] asked = ["msbuild", own, "-noAutoResponse", "-nologo", "-nodeReuse:false", "-getItem:Compile", .. InSolution(build.Repository, build)];
            var run = await RunAsync(build, framework.Length == 0 ? asked : [.. asked, "-p:TargetFramework=" + framework], EvaluationTimeout, cancellationToken);
            missing.AddRange(run.ExitCode == 0 && Compiled(run.Output) is { } files ? files.Select(file => InCopy(build, file)).Where(file => !given.Contains(file)) : [project.File]);
        }
        return missing;
    }

    /// <summary>The full paths of the files MSBuild answers, in JSON; none when it answers something else.</summary>
    private static List<string>? Compiled(string answer)
    {
        try
        {
            using var read = JsonDocument.Parse(answer.AsMemory()[Math.Max(answer.IndexOf('{', StringComparison.Ordinal), 0)..(answer.LastIndexOf('}') + 1)]);
            return [.. read.RootElement.GetProperty("Items").GetProperty("Compile").EnumerateArray().Select(item => item.GetProperty("FullPath").GetString()!)];
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The place of a file of the repository in its copy; a file out of the repository keeps its own.</summary>
    private static string InCopy(Build build, string file) => MigrationWorkspace.IsIn(file, build.Repository) ? Path.Combine(build.Workspace.Repository, Path.GetRelativePath(build.Repository, file)) : file;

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

    /// <summary>Has MSBuild run a target of Foundry, which each project gets through its own imports.</summary>
    private static Task<BoundedProcess.Ended> MsBuildAsync(Build build, string project, string target, string[] properties, TimeSpan timeout, CancellationToken cancellationToken) => RunAsync(build,
    [
        "msbuild", project, "-t:" + target, "-v:q", "-nologo", "-nodeReuse:false", "-p:UseSharedCompilation=false",
        .. build.Imports, .. InSolution(build.Workspace.Repository, build), .. properties,
    ], timeout, cancellationToken);

    /// <summary>
    /// The folder of the solution, from the root of the repository, which only a build of the solution gives its projects
    /// (<c>$(SolutionDir)</c>); none when several folders have one.
    /// </summary>
    private static string? SolutionIn(string repository)
    {
        var folders = Solutions.SelectMany(solution => Directory.EnumerateFiles(repository, solution, SearchOption.AllDirectories)).Select(Path.GetDirectoryName).Distinct().ToList();
        return folders.Count == 1 ? Path.GetRelativePath(repository, folders[0]!) : null;
    }

    private static string[] InSolution(string repository, Build build) =>
        build.Solution is { } solution ? ["-p:SolutionDir=" + Path.GetFullPath(Path.Combine(repository, solution)) + Path.DirectorySeparatorChar] : [];

    /// <summary>What has each project import the targets of Foundry.</summary>
    private static string[] Imports(MigrationWorkspace workspace) =>
    [
        "-p:CustomAfterMicrosoftCommonTargets=" + workspace.Written("Foundry.Migration.targets", Resource("Foundry.Migration.targets")),
        "-p:CustomAfterMicrosoftCommonCrossTargetingTargets=" + workspace.Written("Foundry.Migration.CrossTargeting.targets", Resource("Foundry.Migration.CrossTargeting.targets")),
    ];

    /// <summary>Runs dotnet in the copy of the folder the command runs in, where its <c>global.json</c> is found; one that did not end is a failure.</summary>
    private static async Task<BoundedProcess.Ended> RunAsync(Build build, string[] arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var run = await BoundedProcess.RunAsync(build.Dotnet, arguments, build.Folder, Alone, timeout, cancellationToken);
        return run.ExitCode == BoundedProcess.NotEnded ? throw Failed(build, run.Output) : run;
    }

    /// <summary>The failure of a build, its places given in the repository, not in its copy.</summary>
    private static ConsumerBuildFailedException Failed(Build build, string output) => new(output.Replace(build.Folder + Path.DirectorySeparatorChar, string.Empty, StringComparison.Ordinal).Trim());

    /// <summary>This place of the copy from the folder the command runs in, as it is in the repository; or a place out of it.</summary>
    private static string PathIn(Build build, string place) =>
        (MigrationWorkspace.IsIn(place, build.Workspace.Repository) ? Path.GetRelativePath(build.Folder, place) : place).Replace('\\', '/');

    /// <summary>The folder of the files Foundry adds to what is compiled, written again.</summary>
    private static string AddedFiles(Build build)
    {
        foreach (var name in typeof(DotnetConsumerCompilations).Assembly.GetManifestResourceNames().Where(name => name.StartsWith(Resources + Added, StringComparison.Ordinal)))
        {
            build.Workspace.Written(name[Resources.Length..], Resource(name[Resources.Length..]));
        }
        return build.Workspace.Folder(Added);
    }

    private static string Resource(string name)
    {
        using var reader = new StreamReader(typeof(DotnetConsumerCompilations).Assembly.GetManifestResourceStream(Resources + name)
            ?? throw new InvalidOperationException("Missing resource " + name));
        return reader.ReadToEnd();
    }

    /// <summary>
    /// What is built: by which dotnet, in which workspace; the repository; the copies of the folder the command runs in and of the client; the
    /// targets of Foundry.
    /// </summary>
    private sealed record Build(string Dotnet, MigrationWorkspace Workspace, string Repository, string Folder, string Client, IReadOnlyList<string> Imports)
    {
        /// <summary>The folder of the solution, once the repository is copied.</summary>
        public string? Solution { get; init; }

        /// <summary>The file of what the generator of Foundry is asked, for the one compilation it runs in.</summary>
        public string? Asked { get; init; }
    }
}
