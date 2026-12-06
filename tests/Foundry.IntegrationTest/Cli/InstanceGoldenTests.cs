using System.Text;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The commands that drive a Foundry instance (<c>review</c>, <c>traffic</c>, <c>divergences</c>, <c>workflows</c>,
/// <c>correction</c>, <c>pr</c>) print, write and exit, byte for byte, as the Java command line did against the same
/// simulated instance: a Microcks answering <c>foundry-instance.openapi.yaml</c>. The Java outcome of each command line of
/// <c>cases.txt</c> is frozen in <c>docs/migration/golden/cli/instance</c> by <c>scripts/migration/golden.sh</c>: what it
/// printed on its standard and error outputs, the files it wrote and its exit code. The run is the real entry point of the
/// command line, in a copy of the fixtures.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class InstanceGoldenTests(SharedInfrastructure infrastructure) : IDisposable
{
    private static readonly string[] Fixtures = ["capture.har", "openapi.yaml", "order.arazzo.yaml", "body.md"];

    private readonly string work = Directory.CreateTempSubdirectory("foundry-instance-golden-").FullName;

    public static TheoryData<string> Cases() =>
        [.. File.ReadAllLines(Path.Combine(FoundryInstanceSimulation.Directory, "cases.txt")).Where(line => line.Length > 0 && line[0] != '#').Select(line => line.Split('|')[0])];

    [Theory]
    [MemberData(nameof(Cases))]
    public void The_command_prints_writes_and_exits_as_the_Java_one_did(string name)
    {
        var line = File.ReadAllLines(Path.Combine(FoundryInstanceSimulation.Directory, "cases.txt")).First(candidate => candidate.StartsWith(name + "|", StringComparison.Ordinal)).Split('|', 3);
        var run = Path.Combine(work, name);
        Directory.CreateDirectory(run);
        Fixtures.ToList().ForEach(file => File.Copy(Path.Combine(FoundryInstanceSimulation.Directory, "fixtures", file), Path.Combine(run, file)));
        var arguments = ShellWords.Split(line[2].Replace("{url}", FoundryInstanceSimulation.Address(infrastructure), StringComparison.Ordinal));
        var variables = line[1] == "fr" ? CliRun.French : CliRun.English;

        var result = CliRun.In(run, variables, arguments);

        Assert.Equal(File.ReadAllBytes(Path.Combine(FoundryInstanceSimulation.Directory, name + ".txt")), Encoding.UTF8.GetBytes(Described(result, run)));
    }

    /// <summary>What golden.sh writes for a run: the two outputs, the files written beside the fixtures, the exit code.</summary>
    private static string Described(CliRun result, string run)
    {
        var text = new StringBuilder("--- stdout\n").Append(Anonymous(result.Output, run)).Append("--- stderr\n").Append(Anonymous(result.Errors, run)).Append("--- files\n");
        Directory.GetFiles(run, "*", SearchOption.AllDirectories)
            .Select(file => "./" + Path.GetRelativePath(run, file).Replace('\\', '/'))
            .Where(file => !Fixtures.Contains(file[2..]))
            .Order(StringComparer.Ordinal)
            .ToList()
            .ForEach(file => text.Append("== ").Append(file).Append('\n').Append(Anonymous(File.ReadAllText(Path.Combine(run, file[2..])), run)).Append('\n'));
        return text.Append("--- exit code: ").Append(result.ExitCode).Append('\n').ToString();
    }

    private static string Anonymous(string text, string run) => text.Replace(run, "<work>", StringComparison.Ordinal);

    public void Dispose() => Directory.Delete(work, recursive: true);
}
