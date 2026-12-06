using Foundry.IntegrationTest.Containers;
using Foundry.Infrastructure.Forges;
using Microcks.Testcontainers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// A forge simulated by the shared Microcks of the run (PRD §11 Tests): its description imported once, as the main
/// artifact, with the JS dispatchers and the answers of the simulation as secondary artifacts, all linked from the Java
/// tests' resources. No hand-made HTTP server: every answer is Microcks', and the dispatchers check every write Foundry
/// sends. Port of the shared part of the Java <c>GitHubSimulation</c> and <c>AzureDevOpsSimulation</c>.
/// </summary>
internal sealed class ForgeSimulation(string service, string version, params string[] artifacts)
{
    private readonly Lock gate = new();
    private Uri? imported;

    /// <summary>The simulated forge's base URL, its description imported once.</summary>
    public Uri Url(SharedInfrastructure infrastructure)
    {
        lock (gate)
        {
            if (imported is null)
            {
                infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation(artifacts[0]));
                foreach (var secondary in artifacts.Skip(1))
                {
                    infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation(secondary));
                }
                // Microcks names the API in the path with « + » between words.
                imported = new Uri(infrastructure.Microcks.GetRestMockEndpoint(service, version).OriginalString.Replace(" ", "+", StringComparison.Ordinal).Replace("%20", "+", StringComparison.Ordinal));
            }
            return imported;
        }
    }

    /// <summary>
    /// How many calls the simulated forge answered today, once Microcks has counted every call sent before: the count is
    /// stable for a second.
    /// </summary>
    public async Task<long> SettledCallsAsync(SharedInfrastructure infrastructure)
    {
        var count = await CallsAsync(infrastructure);
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        while (DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
            var again = await CallsAsync(infrastructure);
            if (again == count)
            {
                return count;
            }
            count = again;
        }
        return count;
    }

    private async Task<long> CallsAsync(SharedInfrastructure infrastructure)
    {
        Url(infrastructure);
        return await infrastructure.Microcks.GetServiceInvocationsCountAsync(service, version, null, TestContext.Current.CancellationToken);
    }
}

/// <summary>What a forge gateway logs while a test runs.</summary>
internal sealed class RecordedForgeLog : IForgeLog
{
    private readonly List<(string Level, string Message)> records = [];

    public IReadOnlyList<(string Level, string Message)> Records => records;

    public void Info(string message) => records.Add(("INFO", message));

    public void Warn(string message) => records.Add(("WARNING", message));
}
