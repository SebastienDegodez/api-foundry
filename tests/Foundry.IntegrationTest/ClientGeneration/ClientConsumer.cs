using System.Globalization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The machine of a person who calls the client Kiota generated in their repository (FR-410): one container for the tests of a
/// class, of the oldest version of its language the libraries of Kiota support, started by the first program it runs. The
/// packages <c>foundry client generate</c> gives are installed in it once, from their public index: these tests need that index,
/// which may turn away for a while the address of a machine many share (429), so the installation is tried again after a pause.
/// The container is on the network of the machine, so that the address of the mock the contract gives, that of the shared
/// Microcks on this machine, is the same in it: so on Linux, and with Docker Desktop only once its option « Enable host
/// networking » is on.
/// </summary>
public abstract class ClientConsumer(string image) : IAsyncDisposable
{
    private const int Tries = 3;
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(30);

    private IContainer? container;
    private Task<IContainer>? ready;
    private int copies;

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return container?.DisposeAsync() ?? ValueTask.CompletedTask;
    }

    /// <summary>The files the installation of the packages reads, each at its place in the container.</summary>
    protected abstract IEnumerable<(byte[] Content, string Place)> InstallationFiles();

    /// <summary>The command that installs the packages, once.</summary>
    protected abstract string[] Installation();

    /// <summary>Copies the repository in the container, in a folder of its own, which it answers.</summary>
    protected async Task<string> CopiedAsync(DirectoryInfo repository, CancellationToken token)
    {
        var copy = "/repository-" + Interlocked.Increment(ref copies).ToString(CultureInfo.InvariantCulture);
        await (await ReadyAsync(token)).CopyAsync(repository, copy, ct: token);
        return copy;
    }

    /// <summary>Runs this command once the packages are installed; when they were not, each test tells why.</summary>
    private protected async Task<ProcessRun> RunAsync(string[] command, CancellationToken token) => await RunAsync(await ReadyAsync(token), command, token);

    /// <summary>Runs this command from a copy of the repository, as a person does.</summary>
    private protected Task<ProcessRun> RunInAsync(string copy, string[] command, CancellationToken token) =>
        RunAsync(["sh", "-c", "cd \"$0\" && exec \"$@\"", copy, .. command], token);

    private Task<IContainer> ReadyAsync(CancellationToken token) => ready ??= StartedAsync(token);

    /// <summary>Starts the container, held as soon as it is built, so that it is removed even when its packages cannot be installed.</summary>
    private async Task<IContainer> StartedAsync(CancellationToken token)
    {
        var builder = new ContainerBuilder(image).WithCommand("sleep", "infinity")
            .WithCreateParameterModifier(parameters => parameters.HostConfig!.NetworkMode = "host");
        container = InstallationFiles().Aggregate(builder, (built, file) => built.WithResourceMapping(file.Content, file.Place)).Build();
        await container.StartAsync(token);
        await InstallAsync(container, token);
        return container;
    }

    /// <summary>Installs the packages, each try after a longer pause: what one has downloaded stays in the container for the next.</summary>
    private async Task InstallAsync(IContainer started, CancellationToken token)
    {
        var installed = await RunAsync(started, Installation(), token);
        for (var tried = 1; installed.ExitCode != 0 && tried < Tries; tried++)
        {
            await Task.Delay(Pause * tried, token);
            installed = await RunAsync(started, Installation(), token);
        }

        Assert.True(installed.ExitCode == 0, $"The packages are not installed after {Tries} tries. A 429 below is their public index limiting this machine, not a fault of the client.\n{installed.Output}");
    }

    private static async Task<ProcessRun> RunAsync(IContainer container, string[] command, CancellationToken token)
    {
        var run = await container.ExecAsync(command, token);
        return new ProcessRun((int)(run.ExitCode ?? -1), run.Stdout + run.Stderr);
    }
}
