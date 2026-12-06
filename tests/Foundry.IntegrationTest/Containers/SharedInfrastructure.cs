using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Networks;
using Microcks.Testcontainers;
using Testcontainers.Keycloak;
using Xunit;

[assembly: AssemblyFixture(typeof(Foundry.IntegrationTest.Containers.SharedInfrastructure))]

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The containers every integration test of the run shares, started once and removed at the end of the run
/// (the assembly fixture of xUnit v3): one Microcks, one Keycloak, and on first use the Microcks that Keycloak protects. Same images as the Java tests.
/// Deliberately shared by the whole run, unlike clean-architecture-testing's one container per test class: about
/// twenty containers crashed the cloud machine (see docs/architecture/solution.md).
/// </summary>
public sealed class SharedInfrastructure : IAsyncLifetime
{
    /// <summary>
    /// The xUnit collection of the tests that import into, or compare the state of, the one shared Microcks: they run one after
    /// the other, since an import changes what another test reads (<c>lastUpdate</c> of the services, a refused concurrent import).
    /// </summary>
    public const string MicrocksCollection = "Shared Microcks";

    /// <summary>Microcks' JVM image, the one Java's SharedMicrocks uses (the native image crashes on JS dispatchers).</summary>
    private const string MicrocksImage = "microcks/microcks-uber:1.16.0";

    private const string KeycloakImage = "keycloak/keycloak:26.2.5";

    /// <summary>The name Keycloak answers to on the containers' network: the front-end URL of the Microcks realm.</summary>
    private const string KeycloakAlias = "keycloak";

    private const string KeycloakPort = "8080";

    private const string KeycloakImportDirectory = "/opt/keycloak/data/import/";

    /// <summary>Microcks' re-import of its importers is off, as in Java: a failed fetch would empty their services.</summary>
    private const string NoScheduledImport = "-";

    /// <summary>The largest artifact Microcks takes, as in Java's SharedMicrocks: GitHub's official description is 11 MB, above its default limit.</summary>
    private const string UploadLimit = "50MB";

    private static readonly string Simulations = Path.Combine(AppContext.BaseDirectory, "Simulations");

    private MicrocksContainer? microcks;

    private readonly SemaphoreSlim protectedStart = new(1, 1);

    private MicrocksContainer? protectedMicrocks;

    private KeycloakContainer? keycloak;

    private INetwork? network;

    public MicrocksContainer Microcks => microcks ?? throw new InvalidOperationException("Microcks is not started");

    /// <summary>
    /// A port of this machine the shared Microcks reaches at <c>host.testcontainers.internal</c>, chosen and exposed before
    /// Microcks is created (Testcontainers adds the host to a container it creates afterwards only): the parity contract
    /// test serves the .NET host on it.
    /// </summary>
    public int HostPort { get; private set; }

    public KeycloakContainer Keycloak => keycloak ?? throw new InvalidOperationException("Keycloak is not started");

    /// <summary>
    /// The Microcks protected by realm <c>microcks</c> of Keycloak (Keycloak enabled, same JVM image), started once per run on
    /// first use, as Java's <c>SharedKeycloak.protectedMicrocks()</c> does: it refuses any read without a bearer token.
    /// </summary>
    public async Task<MicrocksContainer> ProtectedMicrocksAsync(CancellationToken cancellation = default)
    {
        await protectedStart.WaitAsync(cancellation);
        try
        {
            if (protectedMicrocks is null)
            {
                var url = $"http://{KeycloakAlias}:{KeycloakPort}";
                var started = new MicrocksBuilder(MicrocksImage)
                    .WithNetwork(network ?? throw new InvalidOperationException("The network is not created"))
                    .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
                    .WithEnvironment("SERVICES_UPDATE_INTERVAL", NoScheduledImport)
                    .WithEnvironment("KEYCLOAK_ENABLED", "true")
                    .WithEnvironment("KEYCLOAK_URL", url)
                    .WithEnvironment("KEYCLOAK_PUBLIC_URL", url)
                    .Build();
                await started.StartAsync(cancellation);
                protectedMicrocks = started;
            }
            return protectedMicrocks;
        }
        finally
        {
            protectedStart.Release();
        }
    }

    /// <summary>The path of a simulation artefact the Java tests import (linked from foundry-app/src/test/resources).</summary>
    public static string Simulation(string relativePath) => Path.Combine(Simulations, relativePath);

    public async ValueTask InitializeAsync()
    {
        HostPort = FreePort();
        await TestcontainersSettings.ExposeHostPortsAsync((ushort)HostPort);
        microcks = new MicrocksBuilder(MicrocksImage)
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .WithEnvironment("SERVICES_UPDATE_INTERVAL", NoScheduledImport)
            .WithEnvironment("SPRING_SERVLET_MULTIPART_MAX_FILE_SIZE", UploadLimit)
            .WithEnvironment("SPRING_SERVLET_MULTIPART_MAX_REQUEST_SIZE", UploadLimit)
            .Build();
        network = new NetworkBuilder().Build();
        var realmDirectory = Directory.CreateTempSubdirectory("keycloak-realm-");
        try
        {
            keycloak = new KeycloakBuilder(KeycloakImage)
                .WithNetwork(network)
                .WithNetworkAliases(KeycloakAlias)
                .WithRealm(MicrocksRealm(realmDirectory))
                .WithResourceMapping(new FileInfo(Simulation("keycloak/foundry-realm.json")), KeycloakImportDirectory)
                .Build();
            await Task.WhenAll(microcks.StartAsync(), keycloak.StartAsync());
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
        finally
        {
            realmDirectory.Delete(recursive: true);
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>Removes every container and the network, even when one of them refuses to go: the first failure is thrown at the end.</summary>
    public async ValueTask DisposeAsync()
    {
        List<Exception> failures = [];
        await Dispose(microcks is null ? static () => ValueTask.CompletedTask : microcks.DisposeAsync, failures);
        await Dispose(protectedMicrocks is null ? static () => ValueTask.CompletedTask : protectedMicrocks.DisposeAsync, failures);
        await Dispose(keycloak is null ? static () => ValueTask.CompletedTask : keycloak.DisposeAsync, failures);
        await Dispose(network is null ? static () => ValueTask.CompletedTask : network.DisposeAsync, failures);
        if (failures.Count > 0)
        {
            throw new AggregateException("Test infrastructure not fully removed", failures);
        }
    }

    private static async ValueTask Dispose(Func<ValueTask> dispose, List<Exception> failures)
    {
        try
        {
            await dispose();
        }
        catch (Exception failure)
        {
            failures.Add(failure);
        }
    }

    /// <summary>
    /// The realm of the protected Microcks, as the Java tests import it, written in <paramref name="directory"/> under
    /// the name Keycloak imports it by; its front-end URL placeholder takes the address the other containers reach
    /// Keycloak at (its alias on the shared network, on its own port).
    /// </summary>
    private static string MicrocksRealm(DirectoryInfo directory)
    {
        var realm = File.ReadAllText(Simulation("keycloak/microcks-realm.json"), Encoding.UTF8)
            .Replace("@KEYCLOAK_URL@", $"http://{KeycloakAlias}:{KeycloakPort}", StringComparison.Ordinal);
        _ = JsonDocument.Parse(realm);
        var path = Path.Combine(directory.FullName, "microcks-realm.json");
        File.WriteAllText(path, realm, Encoding.UTF8);
        return path;
    }
}
