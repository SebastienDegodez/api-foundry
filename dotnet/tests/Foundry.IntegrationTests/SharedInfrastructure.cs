using System.Text;
using System.Text.Json;
using Microcks.Testcontainers;
using Testcontainers.Keycloak;
using Xunit;

[assembly: AssemblyFixture(typeof(Foundry.IntegrationTests.SharedInfrastructure))]

namespace Foundry.IntegrationTests;

/// <summary>
/// The containers every integration test of the run shares, started once and removed at the end of the run
/// (the assembly fixture of xUnit v3): one Microcks, one Keycloak. Same images as the Java tests.
/// </summary>
public sealed class SharedInfrastructure : IAsyncLifetime
{
    /// <summary>Microcks' JVM image, the one Java's SharedMicrocks uses (the native image crashes on JS dispatchers).</summary>
    private const string MicrocksImage = "microcks/microcks-uber:1.16.0";

    private const string KeycloakImage = "keycloak/keycloak:26.2.5";

    /// <summary>Microcks' re-import of its importers is off, as in Java: a failed fetch would empty their services.</summary>
    private const string NoScheduledImport = "-";

    private static readonly string Simulations = Path.Combine(AppContext.BaseDirectory, "Simulations");

    private readonly MicrocksContainer microcks = new MicrocksBuilder(MicrocksImage)
        .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
        .WithEnvironment("SERVICES_UPDATE_INTERVAL", NoScheduledImport)
        .Build();

    private KeycloakContainer? keycloak;

    public MicrocksContainer Microcks => microcks;

    public KeycloakContainer Keycloak => keycloak ?? throw new InvalidOperationException("Keycloak is not started");

    /// <summary>The path of a simulation artefact the Java tests import (linked from foundry-app/src/test/resources).</summary>
    public static string Simulation(string relativePath) => Path.Combine(Simulations, relativePath);

    public async ValueTask InitializeAsync()
    {
        keycloak = new KeycloakBuilder(KeycloakImage).WithRealm(KeycloakRealm()).Build();
        await Task.WhenAll(microcks.StartAsync(), keycloak.StartAsync());
    }

    public async ValueTask DisposeAsync()
    {
        await microcks.DisposeAsync();
        if (keycloak is not null)
        {
            await keycloak.DisposeAsync();
        }
    }

    /// <summary>
    /// The realm of the protected Microcks, as the Java tests import it; its front-end URL placeholder takes the
    /// address the other containers would reach Keycloak at.
    /// </summary>
    private static string KeycloakRealm()
    {
        var realm = File.ReadAllText(Simulation("keycloak/microcks-realm.json"), Encoding.UTF8)
            .Replace("@KEYCLOAK_URL@", "http://keycloak:8080", StringComparison.Ordinal);
        _ = JsonDocument.Parse(realm);
        var path = Path.Combine(Path.GetTempPath(), $"microcks-realm-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, realm, Encoding.UTF8);
        return path;
    }
}
