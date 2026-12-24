using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The roles of the team spaces (A2.2), in the PostgreSQL database every replica shares, its schema applied from the chart's
/// schema project: a role, or a right on a single API, given on one replica is in force on another, and one identifier is kept once.
/// </summary>
public sealed class PostgresSpaceRolesTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly GroupName Auditors = GroupName.Named("acme/auditors")!;

    [Fact]
    public async Task A_role_given_on_one_replica_is_in_force_on_the_other_and_its_identifier_is_kept_once()
    {
        var token = TestContext.Current.CancellationToken;
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        var id = new RoleDecisionId(Guid.NewGuid());
        var decision = new RoleDecision(
            new RoleChange(Auditors, new RoleReplacement(null, SpaceRole.Reader)), new RoleTrace("Thomas", new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero)));

        await first.GetRequiredService<IRoleJournalGateway>().RecordAsync(Payments, id, decision, token);
        await second.GetRequiredService<IRoleJournalGateway>().RecordAsync(Payments, id, decision, token);

        var roles = await second.GetRequiredService<IKeptRolesGateway>().ReadAsync(Payments, token);
        Assert.Equal([decision], roles.Journal());
        Assert.Equal(SpaceRole.Reader, roles.StrongestOf([Auditors]));
    }

    [Fact]
    public async Task A_right_given_on_one_API_on_one_replica_is_in_force_on_the_other_and_its_identifier_is_kept_once()
    {
        var token = TestContext.Current.CancellationToken;
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        var id = new RoleDecisionId(Guid.NewGuid());
        var decision = new ApiRightDecision(
            new ApiRightChange(new HeldApi(Auditors, new ApiName("acme-payments")), new ApiRightReplacement(null, ApiRight.Manage)),
            new RoleTrace("Thomas", new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero)));

        await first.GetRequiredService<IApiRightJournalGateway>().RecordAsync(Payments, id, decision, token);
        await second.GetRequiredService<IApiRightJournalGateway>().RecordAsync(Payments, id, decision, token);

        Assert.Equal([decision], (await second.GetRequiredService<IKeptApiRightsGateway>().ReadAsync(Payments, token)).Journal());
        Assert.Equal([decision], Assert.Single(await second.GetRequiredService<IKeptApiRightsGateway>().ReadAllAsync(token)).InForce());
    }

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddAccessModule(configuration).BuildServiceProvider();
    }
}
