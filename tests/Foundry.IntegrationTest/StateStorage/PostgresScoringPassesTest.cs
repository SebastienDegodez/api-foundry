using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractScores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>#1014 AC-07: two replicas on one PostgreSQL never score a contract at the same time, and a pass of the catalogue does not hold them back.</summary>
public sealed class PostgresScoringPassesTest(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    [Fact]
    public async Task One_replica_at_a_time_does_the_scorings_beside_a_pass_of_the_catalogue()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Started(secret);
        await using var second = Started(secret);
        var ran = new List<string>();

        await first.GetRequiredService<ICatalogueProjectionLock>().AloneAsync(async token =>
        {
            await first.GetRequiredService<ScoringPasses>().AloneAsync(inner =>
            {
                ran.Add("first");
                return second.GetRequiredService<ScoringPasses>().AloneAsync(_ => Told("beside"), inner);
            }, token);
            await second.GetRequiredService<ScoringPasses>().AloneAsync(_ => Told("second"), token);
        }, cancellation);

        Assert.Equal(["first", "second"], ran);

        Task Told(string replica)
        {
            ran.Add(replica);
            return Task.CompletedTask;
        }
    }

    private static ServiceProvider Started(string secret) => new ServiceCollection().AddCatalogueModule(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
    }).Build()).BuildServiceProvider();
}
