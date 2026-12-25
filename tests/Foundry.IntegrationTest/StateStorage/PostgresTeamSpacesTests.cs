using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The journal of the team spaces (A2.2), in the PostgreSQL database every replica shares, its schema applied from the chart's
/// schema project: a space created on one replica is named on another, one identifier is kept once, and of two administrators who
/// create the same space at once on two replicas one is refused; what any store keeps of a space tells its identifier.
/// </summary>
public sealed class PostgresTeamSpacesTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    [Fact]
    public async Task A_space_created_on_one_replica_is_renamed_on_the_other_and_a_decision_is_kept_once()
    {
        var token = TestContext.Current.CancellationToken;
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        var id = NewId();
        var (created, renamed) = (Decision(SpaceStep.Creation, "Équipe Paiements"), Decision(SpaceStep.Renaming, "Paiements Europe"));

        await first.GetRequiredService<ISpaceJournalGateway>().RecordAsync(id, created, token);
        await second.GetRequiredService<ISpaceJournalGateway>().RecordAsync(NewId(), renamed, token);
        await second.GetRequiredService<ISpaceJournalGateway>().RecordAsync(id, created, token);

        var read = await first.GetRequiredService<IKeptSpacesGateway>().ReadAsync(token);
        Assert.Equal([new RecordedSpaceDecision(renamed, created.Change.Named.Name), new RecordedSpaceDecision(created, null)], read.Journal());
        // FR-607: every name it had is withheld from the partners, on either replica.
        Assert.Equal(["paiements", "Équipe Paiements", "Paiements Europe"], await first.GetRequiredService<IGivenSpaceNames>().EverGivenAsync(token));
    }

    [Fact]
    public async Task Of_two_administrators_who_create_a_space_at_once_on_two_replicas_one_is_refused()
    {
        var token = TestContext.Current.CancellationToken;
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);

        var answers = await Task.WhenAll(new[] { first, second }.Select(async replica => await Record.ExceptionAsync(
            () => replica.GetRequiredService<ISpaceJournalGateway>().RecordAsync(NewId(), Decision(SpaceStep.Creation, "Équipe Paiements"), token))));

        Assert.Single(answers, answer => answer is null);
        Assert.Single(answers, answer => answer is SpaceIdentifierTakenException);
        Assert.Single((await first.GetRequiredService<IKeptSpacesGateway>().ReadAsync(token)).Journal());
    }

    [Fact]
    public async Task What_any_store_keeps_of_a_space_tells_its_identifier()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = new PostgresStateDatabase(postgres.SecretOf(await postgres.AppliedDatabaseAsync()));
        await new PostgresContractAudits(database).ReplaceAsync(new TeamSpaceId("audited-team"), SourceKind.File, null, [], token);

        Assert.Equal([new TeamSpaceId("audited-team")], await new DatabaseStateSpaces(database).ReadAsync(token));
    }

    private static RoleDecisionId NewId() => new(Guid.NewGuid());

    private static SpaceDecision Decision(SpaceStep step, string name) =>
        new(new SpaceChange(step, NamedSpace.Typed("paiements", name)), new RoleTrace("Nadia", new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero)));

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
