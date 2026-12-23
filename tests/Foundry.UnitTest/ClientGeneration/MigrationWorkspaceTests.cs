using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// What <c>foundry migrate</c> runs its tools in (FR-505): the copy of the repository, always removed, and the person's token,
/// which no tool it runs receives.
/// </summary>
public sealed class MigrationWorkspaceTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-workspace-");

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public void The_copy_holds_what_a_build_reads_and_leaves_nothing_behind()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "links");
        Write("repo/app/app.csproj", "repo/app/bin/app.dll", "repo/app/obj/project.assets.json", "repo/bin/script.sh", "repo/.git/config", "repo/web/node_modules/a.js", "repo/shared/a.cs", "common/b.cs");
        WriteText("repo/shared/empty.cs", string.Empty);
        Link("repo/app/linked", "repo/shared");
        Link("repo/app/loop", "repo");
        Link("repo/app/outside", "common");
        Link("repo/app/above", ".");
        File.CreateSymbolicLink(PathOf("repo/app/nowhere.cs"), PathOf("repo/gone.cs"));
        File.CreateSymbolicLink(PathOf("repo/app/one.cs"), PathOf("common/b.cs"));
        File.SetAttributes(PathOf("repo/shared/a.cs"), FileAttributes.ReadOnly);

        string copy;
        using (var workspace = MigrationWorkspace.For(PathOf("repo"), PathOf("place")))
        {
            copy = workspace.Repository;

            Assert.Empty(workspace.Copy(PathOf("repo"), TestContext.Current.CancellationToken));

            Assert.Equal(["app/app.csproj", "app/linked/a.cs", "app/linked/empty.cs", "app/one.cs", "app/outside/b.cs", "bin/script.sh", "shared/a.cs", "shared/empty.cs"], FilesIn(copy));
            Assert.All(new DirectoryInfo(copy).EnumerateFileSystemInfos("*", SearchOption.AllDirectories), entry => Assert.Null(entry.LinkTarget));
            Assert.False(new FileInfo(Path.Combine(copy, "shared", "a.cs")).IsReadOnly);
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, new DirectoryInfo(Path.GetDirectoryName(copy)!).UnixFileMode);
        }

        Assert.False(Directory.Exists(Path.GetDirectoryName(copy)));
    }

    // Reading a pipe nothing writes in never ends.
    [Fact]
    public async Task A_pipe_is_not_waited_for()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "mkfifo");
        Write("repo/a.cs");
        await BoundedProcess.RunAsync("/usr/bin/env", ["mkfifo", PathOf("repo/pipe")], folder.FullName, new Dictionary<string, string>(), TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);
        Link("repo/linked", "repo/pipe");
        using var workspace = MigrationWorkspace.For(PathOf("repo"), PathOf("place"));

        var copied = Task.Run(() => workspace.Copy(PathOf("repo"), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken);

        Assert.Same(copied, await Task.WhenAny(copied, Task.Delay(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken)));
        Assert.Equal(["a.cs", "linked", "pipe"], FilesIn(workspace.Repository));
    }

    [Fact]
    public void A_folder_that_cannot_be_listed_is_told_and_the_rest_copied()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            Assert.Skip("a folder closed to the person, which none is to root");
            return;
        }
        Write("repo/a.cs", "repo/data/b.cs", "repo/key.pem");
        File.SetUnixFileMode(PathOf("repo/data"), UnixFileMode.None);
        File.SetUnixFileMode(PathOf("repo/key.pem"), UnixFileMode.None);
        try
        {
            using var workspace = MigrationWorkspace.For(PathOf("repo"), PathOf("place"));

            Assert.Equal([PathOf("repo/data")], workspace.Copy(PathOf("repo"), TestContext.Current.CancellationToken));
            Assert.Equal(["a.cs"], FilesIn(workspace.Repository));
        }
        finally
        {
            File.SetUnixFileMode(PathOf("repo/data"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    // A run killed outright leaves its copy: the next one removes it, and nothing a live run, another machine or a link holds.
    [Fact]
    public void Only_the_copies_no_run_uses_any_more_are_removed()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "links");
        var mine = "place/" + MigrationWorkspace.OfThisMachine;
        Write("repo/a.cs", "kept/b.cs", "kept/" + MigrationWorkspace.InUse, mine + "dead/repository/a.cs", mine + "dead/" + MigrationWorkspace.InUse, mine + "unlocked/repository/a.cs", "place/elsewhere-dead/" + MigrationWorkspace.InUse);
        Link(mine + "dead/repository/out", "kept");
        Link(mine + "link", "kept");
        using var live = MigrationWorkspace.For(PathOf("repo"), PathOf("place"));
        Assert.False(Directory.Exists(PathOf(mine + "dead")));

        using (MigrationWorkspace.For(PathOf("repo"), PathOf("place")))
        {
            Assert.True(Directory.Exists(live.Client));
        }

        Assert.Equal(["kept/b.cs", "kept/" + MigrationWorkspace.InUse], FilesIn(folder.FullName).Where(file => file.StartsWith("kept", StringComparison.Ordinal)));
        Assert.True(Directory.Exists(PathOf(mine + "unlocked")) && Directory.Exists(PathOf(mine + "link")) && Directory.Exists(PathOf("place/elsewhere-dead")));
    }

    // Nothing is written in the repository, even when it is the person's whole home.
    [Fact]
    public void A_repository_that_holds_the_place_of_the_copies_is_refused() =>
        Assert.Throws<IOException>(() => MigrationWorkspace.For(PathOf("repo"), PathOf("repo/.local/share")));

    [Fact]
    public void The_repository_is_the_nearest_folder_git_knows_else_the_folder_itself()
    {
        Write("repo/.git/config", "repo/src/a.cs");

        Assert.Equal(Path.Combine(folder.FullName, "repo"), MigrationWorkspace.RepositoryOf(Path.Combine(folder.FullName, "repo", "src")));
        Assert.Equal(folder.FullName, MigrationWorkspace.RepositoryOf(folder.FullName));
    }

    [Fact]
    public async Task No_tool_receives_the_token_of_the_person()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "/usr/bin/env");
        var before = Environment.GetEnvironmentVariable(BoundedProcess.Token);
        Environment.SetEnvironmentVariable(BoundedProcess.Token, "jeton-de-karim");
        try
        {
            var run = await BoundedProcess.RunAsync("/usr/bin/env", [], folder.FullName, new Dictionary<string, string> { ["ADDED"] = "yes" }, TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken);

            Assert.Equal(0, run.ExitCode);
            Assert.Contains("ADDED=yes", run.Output, StringComparison.Ordinal);
            Assert.DoesNotContain(BoundedProcess.Token, run.Output, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable(BoundedProcess.Token, before);
        }
    }

    [Fact]
    public async Task A_tool_that_does_not_end_in_its_time_is_stopped_and_told()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "/bin/sleep");

        var run = await BoundedProcess.RunAsync("/bin/sleep", ["300"], folder.FullName, new Dictionary<string, string>(), TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);

        Assert.Equal((BoundedProcess.NotEnded, "sleep did not end within 00:00:00.0500000"), (run.ExitCode, run.Output));
    }

    private void Write(params string[] files) => files.ToList().ForEach(file => WriteText(file, "// " + file));

    private void WriteText(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(file))!);
        File.WriteAllText(PathOf(file), text);
    }

    private void Link(string link, string target) => Directory.CreateSymbolicLink(PathOf(link), PathOf(target));

    private string PathOf(string file) => Path.GetFullPath(Path.Combine(folder.FullName, file));

    private static IEnumerable<string> FilesIn(string place) => Directory.EnumerateFiles(place, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.None })
        .Select(file => Path.GetRelativePath(place, file)).Order(StringComparer.Ordinal);
}
