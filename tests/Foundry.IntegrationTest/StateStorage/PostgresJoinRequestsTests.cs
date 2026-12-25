using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The requests to join a team space (A2.10, A2.11) in the PostgreSQL database every replica shares, its schema applied from the chart's schema
/// project: of an acceptance and a refusal given at once on two replicas one counts, and the role of the person agrees with it.
/// </summary>
public sealed class PostgresJoinRequestsTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private const int Rounds = 10;

    private static readonly TeamSpaceId Payments = new("paiements");

    [Fact]
    public async Task Of_an_acceptance_and_a_refusal_at_once_on_two_replicas_one_counts()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        var (one, other) = (first.GetRequiredService<IJoinRequestJournalGateway>(), second.GetRequiredService<IJoinRequestJournalGateway>());
        for (var round = 0; round < Rounds; round++)
        {
            var (id, person) = (new JoinRequestId(Guid.NewGuid()), PersonEmail.Named($"person-{round}@acme.example")!);
            await one.RecordAsync(requests => requests.Ask(new JoinRequest(id, new JoinWish(Payments, person)), By(person.Value)), Stop);
            Assert.Equal(id, Assert.Single((await other.ReadAsync(Stop)).Waiting()).Change.Request.Id);

            var answers = await Task.WhenAll(
                AnsweredAsync(() => one.AcceptAsync(new RoleDecisionId(Guid.NewGuid()), requests => requests.Accept(id, SpaceRole.Contributor, By("Inès")), Stop)),
                AnsweredAsync(() => other.RecordAsync(requests => requests.Refuse(id, By("Nadia")), Stop)));

            Assert.Single(answers, answered => answered);
            Assert.Equal(answers[0] ? SpaceRole.Contributor : null, (await second.GetRequiredService<IRoleJournalGateway>().ReadAsync(Payments, Stop)).StrongestOf([person]));
            Assert.Empty((await one.ReadAsync(Stop)).Waiting());
        }
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleTrace By(string person) => new(person, new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private static async Task<bool> AnsweredAsync(Func<Task> answer)
    {
        try
        {
            await answer();
            return true;
        }
        catch (JoinRequestNotWaitingException)
        {
            return false;
        }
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
