using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Foundry.Domain.ClientGeneration;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Python of a person who calls the client Kiota generated in their repository (FR-410): a container of the oldest Python
/// the libraries of Kiota support, where the packages <c>foundry client generate</c> gives are installed from the public index,
/// each at the version Kiota lists, what they bring at the one of <c>python-constraints.txt</c>. It is on the network of the
/// machine, so that the address of the mock the contract gives, that of the shared Microcks on this machine, is the same in it.
/// </summary>
internal sealed class PythonConsumer : IAsyncDisposable
{
    private const string Image = "python:3.10-alpine";
    private const string Repository = "/checkout-service";
    private const string Constraints = "/python-constraints.txt";

    private readonly IContainer container;

    private PythonConsumer(IContainer container)
    {
        this.container = container;
    }

    /// <summary>A container that holds a copy of the repository at <paramref name="repository"/>, the packages of Kiota installed.</summary>
    public static async Task<PythonConsumer> StartedAsync(DirectoryInfo repository, CancellationToken token)
    {
        var container = new ContainerBuilder(Image)
            .WithCommand("sleep", "infinity")
            .WithCreateParameterModifier(parameters => parameters.HostConfig!.NetworkMode = "host")
            .WithResourceMapping(repository, Repository)
            .WithResourceMapping(new FileInfo(SharedInfrastructure.Simulation("reference/kiota-client/python-constraints.txt")), new FileInfo(Constraints))
            .Build();
        var consumer = new PythonConsumer(container);
        await container.StartAsync(token);
        var packages = new PinnedKiota().PackagesOf(ClientLanguage.Python).Select(package => package.Name + "==" + package.Version);
        var installed = await consumer.RunAsync(["pip", "install", "--no-cache-dir", "--only-binary", ":all:", "--constraint", Constraints, .. packages], token);
        Assert.True(installed.ExitCode == 0, installed.Output);
        return consumer;
    }

    /// <summary>Runs this program of the repository, the generated clients on its path.</summary>
    public Task<ProcessRun> CallAsync(string program, CancellationToken token) =>
        RunAsync(["env", "PYTHONPATH=" + Repository + "/src/generated", "python3", "-W", "error::SyntaxWarning", Repository + "/" + program], token);

    public ValueTask DisposeAsync() => container.DisposeAsync();

    private async Task<ProcessRun> RunAsync(string[] command, CancellationToken token)
    {
        var run = await container.ExecAsync(command, token);
        return new ProcessRun((int)(run.ExitCode ?? -1), run.Stdout + run.Stderr);
    }
}
