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

    [Fact]
    public async Task Of_the_same_request_then_of_the_same_acceptance_at_once_on_two_replicas_one_counts()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IJoinRequestJournalGateway[] replicas = [first.GetRequiredService<IJoinRequestJournalGateway>(), second.GetRequiredService<IJoinRequestJournalGateway>()];
        var claire = PersonEmail.Named("claire@acme.example")!;

        var refusals = await Task.WhenAll(replicas.Concat(replicas).Select(replica => Record.ExceptionAsync(() =>
            replica.RecordAsync(requests => requests.Ask(new JoinRequest(new JoinRequestId(Guid.NewGuid()), new JoinWish(Payments, claire)), By("Claire")), Stop)).AsTask()));
        var id = Assert.Single((await replicas[0].ReadAsync(Stop)).Waiting()).Change.Request.Id;
        var answers = await Task.WhenAll(replicas.Concat(replicas).Select(replica => AnsweredAsync(() =>
            replica.AcceptAsync(new RoleDecisionId(Guid.NewGuid()), requests => requests.Accept(id, SpaceRole.Contributor, By("Inès")), Stop))));

        Assert.Equal(3, refusals.Count(refusal => refusal is JoinRequestAlreadyWaitingException));
        Assert.Single(answers, answered => answered);
        Assert.Single((await first.GetRequiredService<IRoleJournalGateway>().ReadAsync(Payments, Stop)).Journal());
    }

    // Example 9, at the worst moment: the acceptance was decided from no role, and its line is not written yet.
    [Fact]
    public async Task A_role_given_directly_while_a_request_is_accepted_is_not_replaced_by_the_one_accepted()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        var (journal, roles) = (first.GetRequiredService<IJoinRequestJournalGateway>(), second.GetRequiredService<IRoleJournalGateway>());
        var (id, claire) = (new JoinRequestId(Guid.NewGuid()), PersonEmail.Named("claire@acme.example")!);
        await journal.RecordAsync(requests => requests.Ask(new JoinRequest(id, new JoinWish(Payments, claire)), By("Claire")), Stop);
        var directly = new RoleDecision(new RoleChange(claire, new RoleReplacement(null, SpaceRole.Administrator)), By("Nadia"));
        var given = Task.CompletedTask;

        await journal.AcceptAsync(new RoleDecisionId(Guid.NewGuid()), requests =>
        {
            var accepted = requests.Accept(id, SpaceRole.Contributor, By("Inès"));
            given = Task.Run(() => roles.RecordAsync(Payments, new RoleDecisionId(Guid.NewGuid()), directly, Stop), Stop);
            SpinWait.SpinUntil(() => given.IsCompleted, TimeSpan.FromSeconds(1));
            return accepted;
        }, Stop);
        await given;

        Assert.Equal(SpaceRole.Administrator, (await roles.ReadAsync(Payments, Stop)).StrongestOf([claire]));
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
