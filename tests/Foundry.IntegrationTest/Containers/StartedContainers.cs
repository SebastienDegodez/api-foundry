namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The class fixture of a test class that uses the shared containers: declared with <c>IClassFixture&lt;StartedContainers&gt;</c>,
/// it starts them (once per run, see <see cref="SharedInfrastructure.StartAsync"/>) before the first test of the class.
/// </summary>
public sealed class StartedContainers(SharedInfrastructure infrastructure) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await infrastructure.StartAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
