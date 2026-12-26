using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// What the instance allows its personal tokens (A6.2) in the PostgreSQL database every replica shares, its schema applied from the chart's
/// schema project: of administrators who decide at once on two replicas, none undoes what another decided.
/// </summary>
public sealed class PostgresTokenPolicyTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    [Fact]
    public async Task Of_administrators_at_once_on_two_replicas_none_opens_again_what_another_closed()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        ITokenPolicyJournalGateway[] replicas = [first.GetRequiredService<ITokenPolicyJournalGateway>(), second.GetRequiredService<ITokenPolicyJournalGateway>()];
        TokenPolicyChange[] changes = [new(false, new(null, null)), new(null, new(TokenDuration.OfDays(30), null)), new(null, new(null, TokenAbility.Generation)), new(false, new(null, null))];

        await Task.WhenAll(changes.Select((change, turn) => replicas[turn % 2].RecordAsync(
            new RoleDecisionId(Guid.NewGuid()), held => held.Decide(change, new RoleTrace("Nadia", new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero))), Stop)));

        foreach (var replica in replicas)
        {
            var held = await replica.ReadAsync(Stop);
            Assert.Equal(new TokenPolicy(false, new TokenBounds(TokenDuration.OfDays(30), TokenAbility.Generation)), held.InForce());
            Assert.Equal(3, held.Journal().Count);
        }
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddAccessModule(configuration).AddPersonalTokensModule(configuration, _ => new(), _ => null).BuildServiceProvider();
    }
}
