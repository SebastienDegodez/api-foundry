using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// A Foundry instance, simulated: the shared Microcks of the run, holding <c>foundry-instance.openapi.yaml</c>, which answers
/// the HTTP resources the instance commands call at the paths of the Java API (<c>docs/migration/foundry-api-java.yaml</c>)
/// with examples. Imported once per run; the address is the one <c>--foundry-url</c> takes.
/// </summary>
internal static class FoundryInstanceSimulation
{
    private static readonly object Gate = new();
    private static Uri? imported;

    public static string Directory => Path.Combine(CliRun.Workspace, "golden", "cli", "instance");

    /// <summary>The address of the simulated instance; imports the simulation into Microcks the first time.</summary>
    public static string Address(SharedInfrastructure infrastructure)
    {
        lock (Gate)
        {
            if (imported is null)
            {
                infrastructure.Microcks.ImportAsMainArtifact(Path.Combine(Directory, "foundry-instance.openapi.yaml"));
                imported = new Uri(infrastructure.Microcks.GetHttpEndpoint(), "rest/Foundry+Instance+Simulation/1.0");
            }
            return imported.ToString();
        }
    }
}
