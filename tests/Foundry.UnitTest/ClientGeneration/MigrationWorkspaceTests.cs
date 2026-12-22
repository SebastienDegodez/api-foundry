using System.Text.Json;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// What <c>foundry migrate</c> does around the compiler (FR-505), without running it: the copy of the repository, always removed,
/// the projects it builds, the reports it reads, and the person's token, which no tool it runs receives.
/// </summary>
public sealed class MigrationWorkspaceTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-workspace-");

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public void The_copy_holds_what_a_build_reads_and_leaves_nothing_behind()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "links");
        Write("app/app.csproj", "app/bin/app.dll", "app/obj/project.assets.json", "bin/script.sh", ".git/config", "web/node_modules/a.js", "shared/a.cs");
        Directory.CreateSymbolicLink(Path.Combine(folder.FullName, "app", "linked"), Path.Combine(folder.FullName, "shared"));
        Directory.CreateSymbolicLink(Path.Combine(folder.FullName, "app", "loop"), folder.FullName);
        Directory.CreateSymbolicLink(Path.Combine(folder.FullName, "app", "outside"), Path.GetTempPath());
        File.CreateSymbolicLink(Path.Combine(folder.FullName, "app", "nowhere.cs"), Path.Combine(folder.FullName, "gone.cs"));
        File.SetAttributes(Path.Combine(folder.FullName, "shared", "a.cs"), FileAttributes.ReadOnly);

        string copy;
        using (var workspace = MigrationWorkspace.For(folder.FullName))
        {
            copy = workspace.Repository;
            workspace.Copy(folder.FullName, TestContext.Current.CancellationToken);

            Assert.Equal(["app/app.csproj", "app/linked/a.cs", "bin/script.sh", "shared/a.cs"],
                Directory.EnumerateFiles(copy, "*", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(copy, file)).Order(StringComparer.Ordinal));
            Assert.False(new FileInfo(Path.Combine(copy, "shared", "a.cs")).IsReadOnly);
            Assert.False(MigrationWorkspace.IsIn(copy, folder.FullName));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, new DirectoryInfo(Path.GetDirectoryName(copy)!).UnixFileMode);
        }

        Assert.False(Directory.Exists(Path.GetDirectoryName(copy)));
    }

    // Nothing is written in the repository, even when it is the person's whole home.
    [Fact]
    public void A_repository_that_holds_the_place_of_the_copies_is_refused() =>
        Assert.Throws<IOException>(() => MigrationWorkspace.For(Path.GetPathRoot(MigrationWorkspace.Place)!));

    [Fact]
    public void The_repository_is_the_nearest_folder_git_knows_else_the_folder_itself()
    {
        Write("repo/.git/config", "repo/src/a.cs");

        Assert.Equal(Path.Combine(folder.FullName, "repo"), MigrationWorkspace.RepositoryOf(Path.Combine(folder.FullName, "repo", "src")));
        Assert.Equal(folder.FullName, MigrationWorkspace.RepositoryOf(folder.FullName));
    }

    [Fact]
    public void The_projects_that_compile_the_client_and_those_that_reference_them_are_built()
    {
        Write("other/other.csproj", "src/Generated/AcmeOrders/a.cs");
        Project("host/host.csproj", "<ProjectReference Include=\"..\\lib\\lib.csproj\" />");
        Project("lib/lib.csproj", "<Compile Include=\"../src/Generated/**/*.cs\" />");
        Project("tests/tests.csproj", "<ProjectReference Include=\"$(MSBuildThisFileDirectory)../host/host.csproj;../other/other.csproj\" />");
        Project("wrong/wrong.csproj", "<Compile Include=\"$(Somewhere)/*.cs\" /><Compile Include=\"../src/Elsewhere/*.cs\" /><Compile Remove=\"x\" />");

        var projects = ConsumerProjects.Of(folder.FullName, Path.Combine(folder.FullName, "src", "Generated", "AcmeOrders"));

        Assert.Equal(["lib/lib.csproj", "host/host.csproj", "tests/tests.csproj"], projects.Select(project => Path.GetRelativePath(folder.FullName, project).Replace('\\', '/')));
    }

    [Fact]
    public void The_reports_of_the_compiler_give_the_lines_of_the_consumer_alone()
    {
        Write("src/Générés/client.cs", "obj/made.cs", "witness.cs");
        var called = Path.Combine(folder.FullName, "src", "My Api.cs");
        File.WriteAllText(called, "one\n  call(order.Id);\n");
        var (client, witness) = (Path.Combine(folder.FullName, "src", "Générés"), Path.Combine(folder.FullName, "witness.cs"));
        var observations = folder.CreateSubdirectory("observed").FullName;
        Observe(observations, "app.csproj", [called, Path.Combine(client, "client.cs")],
            ("CS0117", "error", "no Id", called, 2, 8, 16), ("CS0117", "error", "no Id", called, 2, 8, 16), ("CS0168", "warning", "unused", called, 1, 1, 2),
            ("CS0618", "warning", "'Order' is obsolete: '" + KiotaMigration.Absent + "'", called, 1, 1, 4),
            ("CS1", "error", "client", Path.Combine(client, "client.cs"), 1, 1, 1), ("CS2", "error", "made", Path.Combine(folder.FullName, "obj", "made.cs"), 1, 1, 1),
            ("CS3", "error", "generator", "Generator/Made.g.cs", 1, 1, 1), ("CS0219", "warning", "witness", witness, 1, 1, 1));
        Observe(observations, "stopped.csproj", []);

        var read = new CompilerObservations(observations, folder.FullName, client, witness);
        var run = read.Run([Path.Combine(folder.FullName, "app.csproj"), Path.Combine(folder.FullName, "stopped.csproj"), Path.Combine(folder.FullName, "absent.csproj")]);

        Assert.True(read.HoldTheClient());
        Assert.Equal(["src/My Api.cs:2 no Id [order.Id]", "src/My Api.cs:1 'Order' is obsolete: '" + KiotaMigration.Absent + "' [one]"],
            run.Findings.Where(finding => finding.Words.Message != "generator").Select(finding => finding.Line.File.Value + ":" + finding.Line.Number + " " + finding.Words.Message + " [" + finding.Words.Code + "]"));
        Assert.Equal(["stopped.csproj", "absent.csproj"], run.Unread.Select(project => project.Value));
    }

    [Fact]
    public void Without_a_project_that_compiled_the_client_nothing_is_known()
    {
        var observations = folder.CreateSubdirectory("observed").FullName;
        Observe(observations, "app.csproj", [Path.Combine(folder.FullName, "a.cs")]);

        Assert.False(new CompilerObservations(observations, folder.FullName, Path.Combine(folder.FullName, "client"), "witness.cs").HoldTheClient());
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

    private void Project(string file, string items) => WriteText(file, "<Project><ItemGroup>" + items + "</ItemGroup></Project>");

    private void WriteText(string file, string text)
    {
        var path = Path.Combine(folder.FullName, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>What a compilation leaves: the files it compiled, and its report, places from 1, the end excluded.</summary>
    private void Observe(string observations, string project, string[] files, params (string Rule, string Level, string Message, string File, int Line, int Column, int End)[] reports)
    {
        var name = Path.Combine(observations, Guid.NewGuid().ToString());
        File.WriteAllLines(name + ".txt", [Path.Combine(folder.FullName, project), .. files]);
        File.WriteAllText(name + ".sarif", JsonSerializer.Serialize(new
        {
            runs = new[]
            {
                new
                {
                    results = reports.Select(report => new
                    {
                        ruleId = report.Rule,
                        level = report.Level,
                        message = new { text = report.Message },
                        locations = new[]
                        {
                            new
                            {
                                physicalLocation = new
                                {
                                    artifactLocation = new { uri = Path.IsPathRooted(report.File) ? new Uri(report.File).AbsoluteUri : report.File },
                                    region = new { startLine = report.Line, startColumn = report.Column, endLine = report.Line, endColumn = report.End },
                                },
                            },
                        },
                    }),
                },
            },
        }), new System.Text.UTF8Encoding(true));
    }
}
