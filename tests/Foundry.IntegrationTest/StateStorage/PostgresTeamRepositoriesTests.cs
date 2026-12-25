using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The journal of the repositories of the team spaces (A2.8), in the PostgreSQL database every replica shares, its schema applied
/// from the chart's schema project: a repository detached on one replica is refused at once on another, one identifier is kept once,
/// and of two administrators who attach the same repository to two spaces at once on two replicas one is asked to confirm.
/// </summary>
public sealed class PostgresTeamRepositoriesTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly RepositoryName PaymentsApi = new(Forge.GitHub, "acme/payments-api");
    private static readonly TeamSpaceId Paiements = new("paiements");

    [Fact]
    public async Task A_repository_detached_on_one_replica_is_out_of_the_space_on_the_other_at_the_next_reading()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        var id = NewId();

        await RecordAsync(first, id, held => held.Attach(In(Paiements), ConfirmedSpaces.None, Trace));
        await RecordAsync(second, id, held => held.Attach(In(Paiements), ConfirmedSpaces.None, Trace));
        var attached = await BoundAsync(second);
        await RecordAsync(second, NewId(), held => held.Detach(In(Paiements), Trace));

        Assert.Equal((true, false), (attached, await BoundAsync(first)));
        Assert.Equal([RepositoryStep.Detachment, RepositoryStep.Attachment],
            (await first.GetRequiredService<IRepositoryJournalGateway>().ReadAsync(Token)).JournalOf(Paiements).Select(decision => decision.Change.Step));
    }

    [Fact]
    public async Task Of_two_administrators_who_attach_a_repository_to_two_spaces_at_once_one_is_asked_to_confirm()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);

        var answers = await Task.WhenAll(new[] { (first, Paiements), (second, new TeamSpaceId("checkout")) }.Select(async one => await Record.ExceptionAsync(
            () => RecordAsync(one.Item1, NewId(), held => held.Attach(In(one.Item2), ConfirmedSpaces.None, Trace)))));

        Assert.Single(answers, answer => answer is null);
        Assert.Single(answers, answer => answer is RepositoryAttachedElsewhereException);
        Assert.Single((await first.GetRequiredService<IInstanceBindings>().OwnersAsync(Token)).OwnerOf(PaymentsApi).Teams);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static RepositoryTrace Trace => new("Nadia", new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero));

    private static SpaceRepository In(TeamSpaceId space) => new(space, PaymentsApi);

    private static RepositoryDecisionId NewId() => new(Guid.NewGuid());

    private static Task RecordAsync(ServiceProvider replica, RepositoryDecisionId id, Func<SpaceRepositories, RepositoryDecision> decide) =>
        replica.GetRequiredService<IRepositoryJournalGateway>().RecordAsync(id, decide, Token);

    private static async Task<bool> BoundAsync(ServiceProvider replica) => (await replica.GetRequiredService<ITeamBindings>().RepositoriesOfAsync(Paiements, Token)).Covers(PaymentsApi);

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddTeamSpaceModule(configuration).BuildServiceProvider();
    }
}
