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
/// The containers every integration test of the run shares, started once on first use and removed at the end of the run (the assembly fixture of
/// xUnit v3): one Microcks, one Keycloak, and on first use the Microcks that Keycloak protects. A test class that uses them declares
/// <see cref="StartedContainers"/>: a run that needs none (the API tests of the mutation run, each in a run of its own) starts none. Deliberately shared by the whole run, unlike
/// clean-architecture-testing's one container per test class: about twenty containers crashed the cloud machine (see docs/architecture/solution.md).
/// </summary>
public sealed class SharedInfrastructure : IAsyncLifetime
{
    /// <summary>
    /// The xUnit collection of the tests that import into, or compare the state of, the one shared Microcks: they run one after
    /// the other, since an import changes what another test reads (<c>lastUpdate</c> of the services, a refused concurrent import).
    /// </summary>
    public const string MicrocksCollection = "Shared Microcks";

    /// <summary>
    /// Microcks' JVM image (the native image crashes on JS dispatchers): the one the tests of an SDK repository Foundry
    /// initialises start (EP-007), from one source.
    /// </summary>
    internal const string MicrocksImage = global::Foundry.Infrastructure.ClientGeneration.DotnetSdkTemplate.MicrocksImage;

    private const string KeycloakImage = "keycloak/keycloak:26.2.5";

    /// <summary>The name Keycloak answers to on the containers' network: the front-end URL of the Microcks realm.</summary>
    public const string KeycloakAlias = "keycloak";

    /// <summary>The port Keycloak listens on inside its container, on the containers' network.</summary>
    public const string KeycloakPort = "8080";

    private const string KeycloakImportDirectory = "/opt/keycloak/data/import/";

    /// <summary>Microcks' re-import of its importers is off: a failed fetch would empty their services.</summary>
    private const string NoScheduledImport = "-";

    /// <summary>The largest artifact Microcks takes: GitHub's official description is 11 MB, above its default limit.</summary>
    private const string UploadLimit = "50MB";

    private static readonly string Simulations = Path.Combine(AppContext.BaseDirectory, "Simulations");

    /// <summary>
    /// Set by the mutation run from the integration tests (mutation-api.yml). Stryker runs the tests of each mutant in a new
    /// test session of the same process, and each session would start and remove the containers again (about 30 s a mutant).
    /// With it, the containers live as long as the process (Ryuk removes them when it ends) and every session shares them.
    /// </summary>
    private static readonly bool KeptForTheProcess = Environment.GetEnvironmentVariable("FOUNDRY_KEEP_TEST_CONTAINERS") == "true";

    private static readonly Containers Kept = new();

    private readonly Containers containers = KeptForTheProcess ? Kept : new();

    public SharedInfrastructure()
    {
        lock (containers)
        {
            containers.Start ??= new(StartContainersAsync);
        }
    }

    public MicrocksContainer Microcks => containers.Microcks ?? throw new InvalidOperationException("Microcks is not started");

    /// <summary>
    /// A port of this machine the shared Microcks reaches at <c>host.testcontainers.internal</c>, chosen and exposed before
    /// Microcks is created (Testcontainers adds the host to a container it creates afterwards only): the contract test
    /// serves the .NET host on it.
    /// </summary>
    public int HostPort => containers.HostPort;

    public KeycloakContainer Keycloak => containers.Keycloak ?? throw new InvalidOperationException("Keycloak is not started");

    /// <summary>The network Keycloak is on, as <see cref="KeycloakAlias"/>: a container of a test joins it to reach Keycloak.</summary>
    public INetwork Network => containers.Network ?? throw new InvalidOperationException("The network is not created");

    /// <summary>
    /// The Microcks protected by realm <c>microcks</c> of Keycloak (Keycloak enabled, same JVM image), started once per run on
    /// first use: it refuses any read without a bearer token.
    /// </summary>
    public async Task<MicrocksContainer> ProtectedMicrocksAsync(CancellationToken cancellation = default)
    {
        await containers.ProtectedStart.WaitAsync(cancellation);
        try
        {
            if (containers.ProtectedMicrocks is null)
            {
                var url = $"http://{KeycloakAlias}:{KeycloakPort}";
                var started = new MicrocksBuilder(MicrocksImage)
                    .WithNetwork(containers.Network ?? throw new InvalidOperationException("The network is not created"))
                    .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
                    .WithEnvironment("SERVICES_UPDATE_INTERVAL", NoScheduledImport)
                    .WithEnvironment("KEYCLOAK_ENABLED", "true")
                    .WithEnvironment("KEYCLOAK_URL", url)
                    .WithEnvironment("KEYCLOAK_PUBLIC_URL", url)
                    .Build();
                await started.StartAsync(cancellation);
                containers.ProtectedMicrocks = started;
            }
            return containers.ProtectedMicrocks;
        }
        finally
        {
            containers.ProtectedStart.Release();
        }
    }

    /// <summary>The path of a simulation artefact the tests import (linked from tests/Resources).</summary>
    public static string Simulation(string relativePath) => Path.Combine(Simulations, relativePath);

    /// <summary>
    /// Imports the simulation artefact at <paramref name="path"/> into the shared Microcks as the main artifact named
    /// <paramref name="artifact"/>. Microcks keeps one main artifact of an API per artifact name: imported under the name of the
    /// contract the other tests import for the same API, the artefact replaces it, where under a name of its own it would stand
    /// beside it, and every later reader of the API would take whichever of the two Microcks lists first.
    /// </summary>
    public void ImportAsMainArtifact(string path, string artifact)
    {
        var named = Directory.CreateTempSubdirectory("microcks-artifact-");
        try
        {
            var copy = Path.Combine(named.FullName, artifact);
            File.Copy(path, copy);
            Microcks.ImportAsMainArtifact(copy);
        }
        finally
        {
            named.Delete(recursive: true);
        }
    }

    /// <summary>Nothing starts with the run: <see cref="StartAsync"/> does, on first use.</summary>
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <summary>Starts Microcks and Keycloak the first time it is called; every later call waits for that same start.</summary>
    public Task StartAsync() => containers.Start!.Value;

    private async Task StartContainersAsync()
    {
        containers.HostPort = FreePort();
        await TestcontainersSettings.ExposeHostPortsAsync((ushort)containers.HostPort);
        containers.Microcks = new MicrocksBuilder(MicrocksImage)
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .WithEnvironment("SERVICES_UPDATE_INTERVAL", NoScheduledImport)
            .WithEnvironment("SPRING_SERVLET_MULTIPART_MAX_FILE_SIZE", UploadLimit)
            .WithEnvironment("SPRING_SERVLET_MULTIPART_MAX_REQUEST_SIZE", UploadLimit)
            .Build();
        containers.Network = new NetworkBuilder().Build();
        var realmDirectory = Directory.CreateTempSubdirectory("keycloak-realm-");
        try
        {
            containers.Keycloak = new KeycloakBuilder(KeycloakImage)
                .WithNetwork(containers.Network)
                .WithNetworkAliases(KeycloakAlias)
                .WithRealm(MicrocksRealm(realmDirectory))
                .WithResourceMapping(new FileInfo(Simulation("keycloak/foundry-realm.json")), KeycloakImportDirectory)
                .WithResourceMapping(new FileInfo(Simulation("keycloak/agents-realm.json")), KeycloakImportDirectory)
                .WithResourceMapping(new FileInfo(Simulation("keycloak/lumen-bank-realm.json")), KeycloakImportDirectory)
                .WithResourceMapping(new FileInfo(Simulation("keycloak/norda-bank-realm.json")), KeycloakImportDirectory)
                .Build();
            await Task.WhenAll(containers.Microcks.StartAsync(), containers.Keycloak.StartAsync());
        }
        catch
        {
            await RemoveContainersAsync();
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

    /// <summary>Removes the containers at the end of the run, unless they are kept for the process (see KeptForTheProcess).</summary>
    public async ValueTask DisposeAsync()
    {
        if (!KeptForTheProcess)
        {
            await RemoveContainersAsync();
        }
    }

    /// <summary>Removes every container and the network, even when one of them refuses to go: the first failure is thrown at the end.</summary>
    private async Task RemoveContainersAsync()
    {
        List<Exception> failures = [];
        await Dispose(containers.Microcks is null ? static () => ValueTask.CompletedTask : containers.Microcks.DisposeAsync, failures);
        await Dispose(containers.ProtectedMicrocks is null ? static () => ValueTask.CompletedTask : containers.ProtectedMicrocks.DisposeAsync, failures);
        await Dispose(containers.Keycloak is null ? static () => ValueTask.CompletedTask : containers.Keycloak.DisposeAsync, failures);
        await Dispose(containers.Network is null ? static () => ValueTask.CompletedTask : containers.Network.DisposeAsync, failures);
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
    /// The realm of the protected Microcks, written in <paramref name="directory"/> under the name Keycloak imports it
    /// by; its front-end URL placeholder takes the address the other containers reach Keycloak at (its alias on the
    /// shared containers.Network, on its own port).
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

    /// <summary>The containers of a run: one per run, or one per process when they are kept (see KeptForTheProcess).</summary>
    private sealed class Containers
    {
        public SemaphoreSlim ProtectedStart { get; } = new(1, 1);

        public Lazy<Task>? Start { get; set; }

        public MicrocksContainer? Microcks { get; set; }

        public MicrocksContainer? ProtectedMicrocks { get; set; }

        public KeycloakContainer? Keycloak { get; set; }

        public INetwork? Network { get; set; }

        public int HostPort { get; set; }
    }
}
