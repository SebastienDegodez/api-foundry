using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;
using Foundry.IntegrationTest.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The journal of the assignments of the APIs (A4.1), in the PostgreSQL database every replica shares, its schema applied from the chart's
/// schema project: what is decided on one replica tells the owner at once on another, before the repository; one identifier is kept once;
/// and of two administrators who assign the same API to the same space at once on two replicas one is refused. Through the HTTP API, the partners
/// are asked about and the rights given on the API alone are withdrawn as in the other storage modes.
/// </summary>
public sealed class PostgresApiAssignmentsTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly ApiName Facture = new("api-facture");
    private static readonly TeamSpaceId Paiements = new("paiements");
    private static readonly ApiOwner Checkout = ApiOwner.Of([new TeamSpaceId("checkout")]);

    [Fact]
    public async Task An_API_assigned_on_one_replica_belongs_to_its_space_on_the_other_until_withdrawn()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        var id = NewId();

        await RecordAsync(first, id, held => held.Assign(new ApiAssignment(Facture, Paiements), [], Read, Trace));
        await RecordAsync(second, id, held => held.Assign(new ApiAssignment(Facture, Paiements), [], Read, Trace));
        var assigned = await OwnerAsync(second);
        await RecordAsync(second, NewId(), held => held.Withdraw(Facture, new PartnersOnceWithdrawn([], LoseIt: false), Read, Trace));

        Assert.Equal((ApiOwner.Of([Paiements]), Checkout), (assigned, await OwnerAsync(first)));
        Assert.Equal([ApiAssignmentStep.Withdrawal, ApiAssignmentStep.Assignment],
            (await first.GetRequiredService<IKeptAssignmentsGateway>().ReadAsync(Token)).Journal().Select(decision => decision.Change.Step));
    }

    [Fact]
    public async Task Of_two_administrators_who_assign_an_API_to_the_same_space_at_once_one_is_refused()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);

        var answers = await Task.WhenAll(new[] { first, second }.Select(async replica => await Record.ExceptionAsync(
            () => RecordAsync(replica, NewId(), held => held.Assign(new ApiAssignment(Facture, Paiements), [], Read, Trace)))));

        Assert.Single(answers, answer => answer is null);
        Assert.Single(answers, answer => answer is ApiAlreadyAssignedException);
        Assert.Single((await first.GetRequiredService<IKeptAssignmentsGateway>().ReadAsync(Token)).Journal());
    }

    [Fact]
    public Task The_partners_of_an_API_are_asked_about_before_it_is_transferred_or_withdrawn() => OnAReplicaAsync(replica => replica.AskAboutThePartnersAsync());

    [Fact]
    public Task A_right_given_on_the_API_alone_is_withdrawn_once_it_is_assigned_to_another_space() =>
        OnAReplicaAsync(replica => replica.WithdrawTheRightGivenOnTheApiAloneAsync());

    /// <summary>A journey through the HTTP API of a replica whose state is in a database of its own.</summary>
    private async Task OnAReplicaAsync(Func<AssignmentsReplica, Task> journey)
    {
        var folder = Directory.CreateTempSubdirectory("foundry-postgresql-assignments-");
        await using (var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string>
        {
            ["foundry.storage.mode"] = "postgresql",
            ["foundry.storage.postgresql.connection-path"] = postgres.SecretOf(await postgres.AppliedDatabaseAsync()),
        }))
        {
            await replica.SeedAsync();
            await journey(replica);
        }

        folder.Delete(recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static PartnersRead Read => new([]);

    private static ApiAssignmentTrace Trace => new("Nadia", new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero));

    private static ApiAssignmentDecisionId NewId() => new(Guid.NewGuid());

    private static Task RecordAsync(ServiceProvider replica, ApiAssignmentDecisionId id, Func<ApiAssignments, ApiAssignmentDecision> decide) =>
        replica.GetRequiredService<IAssignmentJournalGateway>().RecordAsync(id, (held, _) => Task.FromResult(decide(held)), Token);

    /// <summary>The owner of api-facture, whose repository belongs to checkout.</summary>
    private static async Task<ApiOwner> OwnerAsync(ServiceProvider replica) =>
        (await replica.GetRequiredService<ITeamSpaceRepositoryOwners>().AssignedAsync(Token)).OwnerOf(Facture, Checkout);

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
