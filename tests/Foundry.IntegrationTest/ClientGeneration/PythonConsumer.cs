using System.Globalization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Python of a person who calls the client Kiota generated in their repository (FR-410): one container for the tests of a
/// class, of the oldest Python the libraries of Kiota support, started by the first program it runs. The packages
/// <c>foundry client generate</c> gives are installed in it once, from the public index, each at the version Kiota lists, what
/// they bring at the one of <c>python-constraints.txt</c>: these tests need that index. The container is on the network of the
/// machine, so that the address of the mock the contract gives, that of the shared Microcks on this machine, is the same in it:
/// so on Linux, and with Docker Desktop only once its option « Enable host networking » is on.
/// </summary>
public sealed class PythonConsumer : IAsyncDisposable
{
    private const string Image = "python:" + Oldest + "-alpine";
    private const string Constraints = "/python-constraints.txt";

    /// <summary>The oldest Python the libraries of Kiota support.</summary>
    internal const string Oldest = "3.10";

    private IContainer? container;
    private Task<IContainer>? ready;
    private int copies;

    /// <summary>The Python each package of Kiota says it requires, once each.</summary>
    internal async Task<IReadOnlyList<string>> RequiredAsync(CancellationToken token)
    {
        const string Program = "import importlib.metadata, sys; print(*sorted({importlib.metadata.metadata(name)['Requires-Python'] for name in sys.argv[1:]}), sep='|')";
        var run = await RunAsync(await ReadyAsync(token), ["python3", "-c", Program, .. Packages().Select(package => package.Name)], token);
        Assert.True(run.ExitCode == 0, run.Output);
        return run.Output.TrimEnd().Split('|');
    }

    /// <summary>Runs this program of a copy of the repository, that folder of it (<c>src/generated</c>) on the path of its imports.</summary>
    internal async Task<ProcessRun> CallAsync(DirectoryInfo repository, string program, string imports, CancellationToken token)
    {
        var python = await ReadyAsync(token);
        var copy = "/repository-" + Interlocked.Increment(ref copies).ToString(CultureInfo.InvariantCulture);
        await python.CopyAsync(repository, copy, ct: token);
        return await RunAsync(python, ["env", "PYTHONPATH=" + copy + "/" + imports, "python3", "-W", "error::SyntaxWarning", copy + "/" + program], token);
    }

    public ValueTask DisposeAsync() => container?.DisposeAsync() ?? ValueTask.CompletedTask;

    private static IEnumerable<(string Name, string Version)> Packages() =>
        new PinnedKiota().PackagesOf(ClientLanguage.Python).Select(package => (package.Name, package.Version));

    /// <summary>The container, its packages installed once; when they were not, each test tells why.</summary>
    private Task<IContainer> ReadyAsync(CancellationToken token) => ready ??= StartedAsync(token);

    /// <summary>Starts the container, held as soon as it is built, so that it is removed even when its packages cannot be installed.</summary>
    private async Task<IContainer> StartedAsync(CancellationToken token)
    {
        container = new ContainerBuilder(Image)
            .WithCommand("sleep", "infinity")
            .WithCreateParameterModifier(parameters => parameters.HostConfig!.NetworkMode = "host")
            .WithResourceMapping(new FileInfo(SharedInfrastructure.Simulation("reference/kiota-client/python-constraints.txt")), new FileInfo(Constraints))
            .Build();
        await container.StartAsync(token);
        var installed = await RunAsync(container,
            ["pip", "install", "--no-cache-dir", "--only-binary", ":all:", "--constraint", Constraints, .. Packages().Select(package => package.Name + "==" + package.Version)], token);
        Assert.True(installed.ExitCode == 0, installed.Output);
        return container;
    }

    private static async Task<ProcessRun> RunAsync(IContainer container, string[] command, CancellationToken token)
    {
        var run = await container.ExecAsync(command, token);
        return new ProcessRun((int)(run.ExitCode ?? -1), run.Stdout + run.Stderr);
    }
}
