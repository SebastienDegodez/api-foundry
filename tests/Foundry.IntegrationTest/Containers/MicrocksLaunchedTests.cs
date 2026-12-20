using System.Net.Http.Json;
using System.Text.Json;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The tests a team's CI launches in Microcks, as the tests launch them through its REST API: never through Foundry, which
/// only reads them. Each launch waits until Microcks has finished the test and answers the instant it was launched at.
/// </summary>
internal sealed class MicrocksLaunchedTests(Uri microcks)
{
    /// <summary>Inside the Microcks container, its own mocks: a test against them passes.</summary>
    public const string ItsOwnMocks = "http://localhost:8080/rest/";

    /// <summary>A port nothing listens on inside the Microcks container: a test against it fails.</summary>
    public const string Nowhere = "http://localhost:9/";

    private static readonly HttpClient Http = new();
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>Launches a test of these operations of the service against this endpoint, and answers when it was launched.</summary>
    public Task<DateTimeOffset> LaunchAsync(string service, string endpoint, IReadOnlyList<string> operations, CancellationToken cancellation) =>
        LaunchAsync(service, endpoint, operations, null, cancellation);

    /// <summary>
    /// Launches a test of these operations of the service against this endpoint, named as a team's CI names a replay test:
    /// the header <c>X-Foundry-Test-Name</c> set for every operation (EP-003-S05); answers when it was launched.
    /// </summary>
    public async Task<DateTimeOffset> LaunchAsync(string service, string endpoint, IReadOnlyList<string> operations, string? name, CancellationToken cancellation)
    {
        using var launched = await Http.PostAsJsonAsync(new Uri(microcks, "api/tests"), new
        {
            serviceId = service,
            testEndpoint = endpoint,
            runnerType = "OPEN_API_SCHEMA",
            timeout = 5000,
            filteredOperations = operations,
            operationsHeaders = name is null ? null : new { globals = new[] { new { name = "X-Foundry-Test-Name", values = name } } },
        }, cancellation);
        launched.EnsureSuccessStatusCode();
        using var test = JsonDocument.Parse(await launched.Content.ReadAsStringAsync(cancellation));
        var id = test.RootElement.GetProperty("id").GetString();
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var read = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/tests/" + id), cancellation));
            if (!read.RootElement.GetProperty("inProgress").GetBoolean())
            {
                return DateTimeOffset.FromUnixTimeMilliseconds(read.RootElement.GetProperty("testDate").GetInt64());
            }

            Assert.True(DateTimeOffset.UtcNow < deadline, "Microcks did not finish the test " + id);
            await Task.Delay(200, cancellation);
        }
    }

    /// <summary>How many tests of this service Microcks holds.</summary>
    public async Task<long> CountAsync(string serviceId, CancellationToken cancellation)
    {
        using var count = JsonDocument.Parse(await Http.GetStringAsync(new Uri(microcks, "api/tests/service/" + serviceId + "/count"), cancellation));
        return count.RootElement.GetProperty("counter").GetInt64();
    }

    /// <summary>The identifier Microcks gave this service.</summary>
    public async Task<string> ServiceIdAsync(string name, string version, CancellationToken cancellation)
    {
        using var service = JsonDocument.Parse(await Http.GetStringAsync(
            new Uri(microcks, "api/services/" + Uri.EscapeDataString(name + ":" + version) + "?messages=false"), cancellation));
        return service.RootElement.GetProperty("id").GetString()!;
    }
}
