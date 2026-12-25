using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Python of a person who calls the client Kiota generated in their repository (<see cref="ClientConsumer"/>): each package
/// at the version Kiota lists, what they bring at the one of <c>python-constraints.txt</c>.
/// </summary>
public sealed class PythonConsumer() : ClientConsumer("python:" + Oldest + "-alpine@sha256:8ca9f9d0f4df2af674092e7e9d79ce7985e783cecfe070f8ea850801b6520bf7")
{
    private const string Constraints = "/python-constraints.txt";

    /// <summary>The oldest Python the libraries of Kiota support.</summary>
    internal const string Oldest = "3.10";

    /// <summary>The Python each package of Kiota says it requires, once each.</summary>
    internal async Task<IReadOnlyList<string>> RequiredAsync(CancellationToken token)
    {
        const string Program = "import importlib.metadata, sys; print(*sorted({importlib.metadata.metadata(name)['Requires-Python'] for name in sys.argv[1:]}), sep='|')";
        var run = await RunAsync(["python3", "-c", Program, .. Packages().Select(package => package.Name)], token);
        Assert.True(run.ExitCode == 0, run.Output);
        return run.Output.TrimEnd().Split('|');
    }

    /// <summary>Runs this program of a copy of the repository, that folder of it (<c>src/generated</c>) on the path of its imports.</summary>
    internal async Task<ProcessRun> CallAsync(DirectoryInfo repository, string program, string imports, CancellationToken token)
    {
        var copy = await CopiedAsync(repository, token);
        return await RunInAsync(copy, ["env", "PYTHONPATH=" + copy + "/" + imports, "python3", "-W", "error::SyntaxWarning", program], token);
    }

    protected override IEnumerable<(byte[] Content, string Place)> InstallationFiles() =>
        [(File.ReadAllBytes(SharedInfrastructure.Simulation("reference/kiota-client/python-constraints.txt")), Constraints)];

    protected override string[] Installation() =>
        ["pip", "install", "--no-cache-dir", "--only-binary", ":all:", "--constraint", Constraints, .. Packages().Select(package => package.Name + "==" + package.Version)];

    private static IEnumerable<(string Name, string Version)> Packages() =>
        new PinnedKiota().PackagesOf(ClientLanguage.Python).Select(package => (package.Name, package.Version));
}
