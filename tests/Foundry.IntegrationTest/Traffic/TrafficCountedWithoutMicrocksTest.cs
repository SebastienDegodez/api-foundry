using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Cli;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The traffic counted by a replica started while Microcks does not answer, with what a former replica read in it (FR-102), on the
/// production wiring: a Microcks over HTTP that stops answering, the volume the replicas share. The counts kept tell what was counted.
/// </summary>
public sealed class TrafficCountedWithoutMicrocksTest : IDisposable
{
    private const string Refund = "{\"amount\":2500}";

    private const string Contract =
        """
        openapi: 3.0.3\ninfo: { title: acme-payments, version: 2.3.0 }\npaths:\n  /refunds: { post: { operationId: refunds.create, responses: { '201': { description: ok } } } }\n
        """;

    private static readonly DateTimeOffset Started = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo volume = Directory.CreateTempSubdirectory("foundry-counted-without-microcks-");
    private readonly LocalAnswers microcks;
    private volatile bool answers = true;

    public TrafficCountedWithoutMicrocksTest() => microcks = new LocalAnswers(target => answers ? Answer(target) : (503, "{}"));

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        microcks.Dispose();
        volume.Delete(recursive: true);
    }

    [Fact]
    public async Task A_replica_started_during_the_outage_counts_the_calls_of_a_flow_bound_by_its_label()
    {
        await ReadMicrocksOnceAsync();
        answers = false;

        Assert.Contains("acme-payments", await CountedByAReplicaOf(microcks.Address), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_API_deleted_from_the_catalogue_is_not_counted_from_the_last_reading()
    {
        await ReadMicrocksOnceAsync();
        answers = false;

        Assert.DoesNotContain("acme-payments", await CountedByAReplicaOf(microcks.Address, DeleteAsync), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_API_deleted_from_the_catalogue_is_still_read_so_that_it_is_counted_once_restored()
    {
        answers = false;
        using (var replica = new CountsReplica(microcks.Address, volume.FullName, new ManualClock(Started)))
        {
            _ = replica.Client;
            await DeleteAsync(replica.Services);
        }

        answers = true;
        await ReadMicrocksOnceAsync();
    }

    [Fact]
    public async Task An_instance_Microcks_was_taken_from_counts_nothing_from_the_last_reading()
    {
        await ReadMicrocksOnceAsync();

        Assert.DoesNotContain("acme-payments", await CountedByAReplicaOf(string.Empty), StringComparison.Ordinal);
    }

    /// <summary>The projector of a first replica keeps what Microcks holds, at its start.</summary>
    private async Task ReadMicrocksOnceAsync()
    {
        using var first = new CountsReplica(microcks.Address, volume.FullName, new ManualClock(Started));
        _ = first.Client;
        var folder = Path.Combine(volume.FullName, ".microcks");
        for (var deadline = DateTimeOffset.UtcNow.AddSeconds(30); DateTimeOffset.UtcNow < deadline && Kept(folder) < 2;)
        {
            await Task.Delay(50, Stop);
        }

        // The list of its APIs and the contract of acme-payments.
        Assert.Equal(2, Kept(folder));
    }

    private static int Kept(string folder) => Directory.Exists(folder) ? Directory.GetFiles(folder, "*.json").Length : 0;

    /// <summary>The counts a replica keeps of three refunds once it stops cleanly.</summary>
    private async Task<string> CountedByAReplicaOf(string address, Func<IServiceProvider, Task>? before = null)
    {
        using (var replica = new CountsReplica(address, volume.FullName, new ManualClock(Started.AddHours(1))))
        {
            _ = replica.Client;
            await (before?.Invoke(replica.Services) ?? Task.CompletedTask);
            await replica.ReceiveAsync(3, Refund, string.Empty, Stop);
        }

        var counts = Assert.Single(volume.GetFiles("*.json", SearchOption.AllDirectories), file => file.Directory!.Name == "traffic-counts");
        return await File.ReadAllTextAsync(counts.FullName, Stop);
    }

    private static Task DeleteAsync(IServiceProvider services) => services.GetRequiredService<IApiDeletionJournalGateway>().RecordAsync(
        new ApiDeletionDecisionId(Guid.NewGuid()),
        (held, _) => Task.FromResult(held.Delete(new ApiName("acme-payments"), ApiOwner.Common(), new OutsideReaders([], []), new ApiDeletionTrace("Nadia", DateTimeOffset.UnixEpoch))), Stop);

    private static (int Status, string Body) Answer(string target) => target switch
    {
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) =>
            (200, """[{"id":"s1","name":"acme-payments","version":"2.3.0","type":"REST","metadata":{"labels":{"foundry-service-name":"refunds-svc"}}}]"""),
        _ when target.StartsWith("/api/services/", StringComparison.Ordinal) => (200, """{"service":{"id":"s1","name":"acme-payments","version":"2.3.0","type":"REST"},"messagesMap":{}}"""),
        "/api/resources/service/s1" => (200, "[{\"type\":\"OPEN_API_SPEC\",\"name\":\"acme-payments.yaml\",\"mainArtifact\":true,\"content\":\"" + Contract.Trim() + "\"}]"),
        _ => (200, "[]"),
    };
}
