using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Traffic;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The services seen calling an operation in the recette traffic (EP-003-S01, FR-303, NFR-02, NFR-03) against the shared
/// Microcks of the run: the walking skeleton, a replica of payments-team that receives on its OTLP receiver, in one export,
/// calls of refunds.create from refunds-svc each the child of a client span of checkout-service, counts them, projects the
/// catalogue, and answers <c>GET /api/portal/apis/{name}/operations/{operation}</c> to Inès.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class OperationConsumersApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string RefundsCreate = "/api/portal/apis/acme-payments/operations/refunds.create";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-operation-consumers-");

    public void Dispose() => shared.Delete(recursive: true);

    // Walking skeleton of S1_Inès voit sur la page de refunds.create les services repérés par leurs spans clients, avec leurs appels, datés
    [Fact]
    public async Task S1_Walking_skeleton_Ines_sees_on_the_page_of_refunds_create_checkout_service_named_by_its_client_spans_with_its_calls()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        // The label that binds the flow refunds-svc of the replica to acme-payments 2.3.0 (E2.4).
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0-metadata.yaml"));
        using var replica = new CountsReplica(
            infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), shared.FullName, new ManualClock(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero)));
        await replica.ReceiveCalledByAsync(1284, "checkout-service", "{\"paymentId\":\"pay_8F3K2Q\",\"amount\":4999}", token);
        Assert.Equal(1284, CountsReplica.CallsOf(await replica.OperationOnceCountedAsync("POST /refunds", 1284, token)));

        var traffic = await OnceSeen(replica, RefundsCreate, token);

        Assert.Equal(JsonValueKind.Array, traffic.GetProperty("consumers").ValueKind);
        var consumer = Assert.Single(traffic.GetProperty("consumers").EnumerateArray());
        Assert.Equal(["calls", "service"], consumer.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal(("checkout-service", 1284), (consumer.GetProperty("service").GetString(), consumer.GetProperty("calls").GetInt32()));
    }

    /// <summary>
    /// The traffic of the operation as the replica answers it once it shows a service consuming it, moving the clock of the
    /// replica ten minutes at a time (a pass of the projection each), or as it is after the patience.
    /// </summary>
    private static async Task<JsonElement> OnceSeen(CountsReplica replica, string path, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            var page = JsonDocument.Parse(await replica.TextAsync(path, token)).RootElement.Clone();
            var traffic = page.TryGetProperty("operation", out var operation) && operation.ValueKind == JsonValueKind.Object
                && operation.TryGetProperty("traffic", out var counted) && counted.ValueKind == JsonValueKind.Object
                ? counted
                : default;
            var seen = traffic.ValueKind == JsonValueKind.Object
                && traffic.TryGetProperty("consumers", out var consumers) && consumers.ValueKind == JsonValueKind.Array && consumers.GetArrayLength() > 0;
            if (seen || DateTimeOffset.UtcNow > deadline)
            {
                Assert.Equal(JsonValueKind.Object, traffic.ValueKind);
                return traffic;
            }
            replica.Clock.MoveTo(replica.Clock.GetUtcNow() + TimeSpan.FromMinutes(10));
            await Task.Delay(TimeSpan.FromMilliseconds(300), token);
        }
    }
}
