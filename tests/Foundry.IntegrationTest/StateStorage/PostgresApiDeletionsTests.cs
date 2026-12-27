using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Foundry.IntegrationTest.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The deletions of the APIs (A2.9) in the PostgreSQL database every replica shares, its schema applied from the chart's schema project: of
/// two decisions given at once on two replicas one counts, and the other replica reads it from the next request on. Through the HTTP API,
/// the journey of the other storage modes.
/// </summary>
public sealed class PostgresApiDeletionsTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private const int Rounds = 10;

    [Fact]
    public async Task Of_two_deletions_or_two_restorations_at_once_on_two_replicas_one_counts()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        for (var round = 0; round < Rounds; round++)
        {
            var api = new ApiName($"api-{round}");

            var deletions = await AtOnceAsync(first, second, held => held.Delete(api, ApiOwner.Common(), Nobody, ByNadia));
            Assert.Single(deletions, refusal => refusal is null);
            Assert.Single(deletions, refusal => refusal is ApiAlreadyDeletedException);
            Assert.Equal([api], await second.GetRequiredService<IDeletedApis>().DeletedAsync(Stop));

            var restorations = await AtOnceAsync(first, second, held => held.Restore(api, null, Nobody, ByNadia));
            Assert.Single(restorations, refusal => refusal is null);
            Assert.Single(restorations, refusal => refusal is ApiNotDeletedException);
            Assert.Empty(await first.GetRequiredService<IDeletedApis>().DeletedAsync(Stop));
        }
    }

    [Fact]
    public async Task A_deleted_API_does_not_come_back_with_a_new_version_and_a_restored_one_is_as_it_was()
    {
        var folder = Directory.CreateTempSubdirectory("foundry-postgresql-deletions-");
        await using (var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string>
        {
            ["foundry.storage.mode"] = "postgresql",
            ["foundry.storage.postgresql.connection-path"] = postgres.SecretOf(await postgres.AppliedDatabaseAsync()),
        }))
        {
            await replica.SeedDeletableAsync();
            await replica.DeleteThenRestoreAsync();
        }

        folder.Delete(recursive: true);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static OutsideReaders Nobody => new([], []);

    private static ApiDeletionTrace ByNadia => new("Nadia", new DateTimeOffset(2027, 2, 3, 9, 0, 0, TimeSpan.Zero));

    private static Task<Exception?[]> AtOnceAsync(ServiceProvider first, ServiceProvider second, Func<ApiDeletions, ApiDeletionDecision> decide) =>
        Task.WhenAll(new[] { first, second }.Select(async replica => await Record.ExceptionAsync(() => replica.GetRequiredService<IApiDeletionJournalGateway>()
            .RecordAsync(new ApiDeletionDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(decide(held)), Stop))));

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddStateStorageModule(configuration).BuildServiceProvider();
    }
}
