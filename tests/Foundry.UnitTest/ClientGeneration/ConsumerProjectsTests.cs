using System.Text.Json;
using Foundry.Application.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// What <c>foundry migrate</c> reads of the consumer's projects (FR-505), without running MSBuild nor the compiler: which projects
/// use the client, from what MSBuild evaluated of them, those it refuses to build, those it says it did not read; and the reports
/// of the compiler.
/// </summary>
public sealed class ConsumerProjectsTests : IDisposable
{
    private const string Client = "src/Generated/AcmeOrders";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-projects-");
    private readonly string copy;
    private readonly string repository;

    public ConsumerProjectsTests()
    {
        (copy, repository) = (folder.CreateSubdirectory("copy").FullName, folder.CreateSubdirectory("repository").FullName);
    }

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public void The_projects_that_compile_the_client_and_those_that_reference_them_are_built()
    {
        Described("other/other.csproj", "net10.0", "compile=Program.cs");
        Described("host/host.csproj", "net10.0", @"reference=..\lib\lib.csproj");
        Described("lib/lib.csproj", "net10.0", "compile=../" + Client + "/Models/Order.cs");
        Described("tests/tests.fsproj", "net10.0", "reference=../other/other.csproj", "reference=" + copy + "/host/host.csproj");

        Assert.Equal(["lib/lib.csproj", "host/host.csproj", "tests/tests.fsproj"], Using());
        Assert.Empty(Projects().Unread());
    }

    // A project may reference the client for one of its frameworks only.
    [Fact]
    public void A_project_is_read_for_each_of_its_frameworks()
    {
        Described("lib/lib.csproj", "net10.0", "compile=../" + Client + "/Models/Order.cs");
        Frameworks("app/app.csproj", "net10.0", "netstandard2.0");
        Described("app/app.csproj", "net10.0");
        Described("app/app.csproj", "netstandard2.0", "reference=../lib/lib.csproj");

        Assert.Equal(["lib/lib.csproj", "app/app.csproj"], Using());
        Assert.Equal(["net10.0", "netstandard2.0"], Projects().Using(PathOf(Client))[1].Frameworks);
    }

    // It may use the client: it is told, never left out in silence.
    [Fact]
    public void A_project_of_which_nothing_is_known_is_told()
    {
        Project("broken/broken.csproj");
        Frameworks("half/half.csproj", "net10.0", "net8.0-windows");
        Described("half/half.csproj", "net10.0");
        Described("solution/solution.csproj", "net10.0", "reference=lib/checkout.csproj");
        Described("absolute/absolute.csproj", "net10.0", "reference=" + repository + "/lib/lib.csproj");
        Described("real/real.csproj", "net10.0", "compile=" + repository + "/" + Client + "/Models/Order.cs");
        Described("known/known.csproj", "net10.0", "solution=*Undefined*", "compile=/elsewhere/Shared.cs");
        Described("vanished/vanished.csproj", "net10.0", "solution=*Undefined*");
        Write("vanished/vanished.csproj", "<Project><ItemGroup><ProjectReference Include=\"$(SolutionDir)lib/checkout.csproj\" /></ItemGroup></Project>");

        Assert.Equal(["absolute", "broken", "half", "real", "solution", "vanished"], Projects().Unread().Select(project => Path.GetFileNameWithoutExtension(project.File)));
    }

    // Built, it would write in the repository, or in what the person built elsewhere.
    [Theory]
    [InlineData("output={0}/obj/", "{0}/obj/")]
    [InlineData("output=../../repository/bin/", "../../repository/bin/")]
    [InlineData("output=/var/artifacts/", "/var/artifacts/")]
    [InlineData("reference={0}/lib/lib.csproj", "{0}/lib/lib.csproj")]
    [InlineData("compile={0}/src/Api.cs", "{0}/src/Api.cs")]
    public void A_project_whose_build_leaves_the_copy_is_refused_be_it_only_referenced(string fact, string place)
    {
        Directory.CreateDirectory(Path.Combine(repository, "lib"));
        File.WriteAllText(Path.Combine(repository, "lib", "lib.csproj"), string.Empty);
        Described("tools/tools.csproj", "net10.0", fact.Replace("{0}", repository, StringComparison.Ordinal));
        Described("app/app.csproj", "net10.0", "output=obj/", "output=" + copy + "/app/obj/", "reference=../tools/tools.csproj", "compile=../" + Client + "/Models/Order.cs");
        var projects = Projects();

        var refusal = Assert.Throws<ConsumerBuildLeavesCopyException>(() => projects.RequireInCopy(projects.Using(PathOf(Client)), PathOf("app")));

        Assert.Equal(("../tools/tools.csproj", place.Replace("{0}", repository, StringComparison.Ordinal)), (refusal.Project, refusal.Place));
    }

    [Fact]
    public void A_project_that_is_not_built_may_write_anywhere()
    {
        Described("other/other.csproj", "net10.0", "output=/var/artifacts/");
        Described("app/app.csproj", "net10.0", "output=obj/", "compile=../" + Client + "/Models/Order.cs");
        var projects = Projects();

        Assert.Null(Record.Exception(() => projects.RequireInCopy(projects.Using(PathOf(Client)), copy)));
    }

    [Fact]
    public void The_reports_of_the_compiler_give_the_lines_of_the_consumer_alone()
    {
        var (called, spaced) = (PathOf("src/My Api.cs"), PathOf("src/Ordé #1%20 v.cs"));
        Write("src/My Api.cs", "one\n  call(order.Id);\n");
        Write("src/Ordé #1%20 v.cs", "x");
        var (client, added) = (PathOf(Client), PathOf("../added"));
        var witness = (KiotaMigration.Absent, "warning", "'Absent' is for evaluation purposes only", Path.Combine(added, "FoundryWitness.cs"), 1, 1, 1);
        Described("app.csproj", "net10.0");
        Described("stopped.csproj", "net10.0");
        Described("absent.csproj", "net10.0");
        Frameworks("half.csproj", "net10.0", "netstandard2.0");
        Described("half.csproj", "net10.0");
        Described("half.csproj", "netstandard2.0");
        Observe("app.csproj", [called, spaced, Path.Combine(client, "client.cs")],
            ("CS0117", "error", "no Id", called, 2, 8, 16), ("CS0117", "error", "no Id", called, 2, 8, 16), ("CS0168", "warning", "unused", called, 1, 1, 2),
            (KiotaMigration.Absent, "warning", "'Order' is for evaluation purposes only and may change.", called, 1, 1, 4), ("CS4", "error", "named", spaced, 1, 1, 2),
            ("CS1", "error", "client", Path.Combine(client, "client.cs"), 1, 1, 1), ("CS2", "error", "made", PathOf("obj/made.cs"), 1, 1, 1),
            ("CS3", "error", "generator", "Generator/Made.g.cs", 1, 1, 1), ("CS0436", "warning", "twice", Path.Combine(added, "RequiredMemberAttribute.cs"), 1, 1, 1), witness);
        Observe("stopped.csproj", []);
        Observe("half.csproj", [called], witness);

        var read = new CompilerObservations(PathOf("../observed"), copy, client, added);
        var run = read.Run(Projects().All);

        Assert.True(read.HoldTheClient());
        Assert.Equal(["src/My Api.cs:2 no Id [order.Id]", "src/My Api.cs:1 'Order' is not in the client of the version aimed at [one]", "src/Ordé #1%20 v.cs:1 named [x]"],
            run.Findings.Where(finding => finding.Words.Message != "generator").Select(finding => finding.Line.File.Value + ":" + finding.Line.Number + " " + finding.Words.Message + " [" + finding.Words.Code + "]"));
        Assert.Equal([("absent.csproj", ""), ("half.csproj", "netstandard2.0"), ("stopped.csproj", "")], run.Unread.Select(place => (place.Path.Value, place.Framework)));
        Assert.Equal([called], read.FilesOf(Projects().All.Single(project => project.File == PathOf("half.csproj")), "net10.0"));
    }

    // MSBuild starts again a project it compiled in the same run, as the reference of another, and finds nothing to compile: no report.
    [Theory]
    [InlineData("app.csproj", "net10.0", true)]
    [InlineData("app.csproj", "net8.0", false)]
    [InlineData("other.csproj", "net10.0", false)]
    public void A_compilation_without_report_is_one_that_stopped_unless_the_same_was_read(string project, string framework, bool whole)
    {
        Observe("app.csproj", [PathOf("a.cs")]);
        Facts("observed", ["project=" + PathOf(project), "framework=" + framework]);

        Assert.Equal(whole, new CompilerObservations(PathOf("../observed"), copy, PathOf(Client), PathOf("../added")).AreWhole());
    }

    [Fact]
    public void A_report_cut_short_is_that_of_a_compiler_that_stopped()
    {
        Observe("app.csproj", [PathOf("a.cs")]);
        File.WriteAllText(Facts("observed", ["project=" + PathOf("app.csproj"), "framework=net10.0"]) + ".sarif", "{");

        Assert.False(new CompilerObservations(PathOf("../observed"), copy, PathOf(Client), PathOf("../added")).AreWhole());
    }

    [Fact]
    public void Without_a_project_that_compiled_the_client_nothing_is_known()
    {
        Observe("app.csproj", [PathOf("a.cs")]);

        Assert.False(new CompilerObservations(PathOf("../observed"), copy, PathOf(Client), PathOf("../added")).HoldTheClient());
    }

    private ConsumerProjects Projects() => new(folder.CreateSubdirectory("described").FullName, copy, repository);

    private IEnumerable<string> Using() => Projects().Using(PathOf(Client)).Select(project => Path.GetRelativePath(copy, project.File).Replace('\\', '/'));

    private void Project(string file) => Write(file, "<Project />");

    /// <summary>What FoundryDescribe writes of a project for one framework.</summary>
    private void Described(string project, string framework, params string[] facts)
    {
        Project(project);
        Facts("described", ["project=" + PathOf(project), "framework=" + framework, "output=", .. facts]);
    }

    /// <summary>And of a project of several frameworks, before it is described for each.</summary>
    private void Frameworks(string project, params string[] frameworks)
    {
        Project(project);
        Facts("described", ["project=" + PathOf(project), .. frameworks.Select(framework => "framework=" + framework)]);
    }

    private string Facts(string place, IEnumerable<string> facts)
    {
        var name = Path.Combine(folder.CreateSubdirectory(place).FullName, Guid.NewGuid().ToString());
        File.WriteAllLines(name + ".txt", facts);
        return name;
    }

    private string PathOf(string file) => Path.GetFullPath(Path.Combine(copy, file));

    private void Write(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(file))!);
        File.WriteAllText(PathOf(file), text);
    }

    /// <summary>What a compilation leaves: the files it compiled, and its report, places from 1, the end excluded.</summary>
    private void Observe(string project, string[] files, params (string Rule, string Level, string Message, string File, int Line, int Column, int End)[] reports)
    {
        var name = Facts("observed", ["project=" + PathOf(project), "framework=net10.0", .. files.Select(file => "compile=" + file)]);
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
