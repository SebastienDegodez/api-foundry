using Foundry.Application.Access;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.IntegrationTest.Api;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The archiving of the team spaces (A2.2) in the PostgreSQL database every replica shares, its schema applied from the chart's schema project:
/// of an archiving and an assignment made at once on two replicas, the second reads the first, so that no API ever belongs to an archived
/// space. Through the HTTP API, the journey of the other storage modes.
/// </summary>
public sealed class PostgresArchivedSpacesTests(PostgresServer postgres) : IClassFixture<PostgresServer>, IDisposable
{
    private const int Rounds = 10;

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-postgresql-archives-");

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public async Task Of_two_archivings_at_once_on_two_replicas_one_counts_and_an_API_assigned_meanwhile_stops_it_or_is_refused()
    {
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Replica(secret);
        await using var second = Replica(secret);
        for (var round = 0; round < Rounds; round++)
        {
            var (twice, contested, api) = (new TeamSpaceId($"twice-{round}"), new TeamSpaceId($"space-{round}"), new ApiName($"api-{round}"));

            var archivings = await Task.WhenAll(AtOnce(() => ArchiveAsync(first, twice)), AtOnce(() => ArchiveAsync(second, twice)));
            Assert.Single(archivings, refusal => refusal is null);
            Assert.Single(archivings, refusal => refusal is SpaceAlreadyArchivedException);

            var refusals = await Task.WhenAll(AtOnce(() => ArchiveAsync(first, contested)), AtOnce(() => second.Services.GetRequiredService<IAssignmentJournalGateway>().RecordAsync(
                new ApiAssignmentDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(held.Assign(new ApiAssignment(api, contested), [], PartnersRead.None, new ApiAssignmentTrace("Nadia", By.At))), Stop)));
            var refused = Assert.Single(refusals, refusal => refusal is not null);
            Assert.True(refused is SpaceOwnsApisException or SpaceArchivedException, refused.ToString());
            var archived = (await second.Services.GetRequiredService<IKeptSpaceArchivesGateway>().ReadAsync(Stop)).Now().Contain(contested);
            Assert.Equal(archived, (await first.Services.GetRequiredService<IKeptAssignmentsGateway>().ReadAsync(Stop)).InForce().SpaceOf(api) is null);
        }
    }

    [Fact]
    public async Task A_space_that_owns_no_API_is_archived_then_restored_as_it_was()
    {
        await using var replica = Replica(postgres.SecretOf(await postgres.AppliedDatabaseAsync()));

        await replica.ArchiveThenRestoreAsync();
    }

    [Fact]
    public async Task An_archived_space_validates_no_claim_and_makes_none_until_it_is_restored()
    {
        await using var replica = Replica(postgres.SecretOf(await postgres.AppliedDatabaseAsync()));

        await replica.CountNoArchivedSpaceAsAnotherTeamAsync();
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static RoleTrace By => new("Nadia", new DateTimeOffset(2027, 1, 20, 9, 0, 0, TimeSpan.Zero));

    private static Task ArchiveAsync(AssignmentsReplica replica, TeamSpaceId space) => replica.Services.GetRequiredService<ISpaceArchiveJournalGateway>().ArchiveAsync(new RoleDecisionId(Guid.NewGuid()),
        (held, assigned) => held.Archive(space, new ApisToTransfer(assigned.Names().Where(api => assigned.SpaceOf(api) == space), 0), By), Stop);

    private static Task<Exception?> AtOnce(Func<Task> decision) => Task.Run(async () => await Record.ExceptionAsync(decision), Stop);

    private AssignmentsReplica Replica(string secret) => new(folder.FullName, new Dictionary<string, string>
    {
        ["foundry.storage.mode"] = "postgresql",
        ["foundry.storage.postgresql.connection-path"] = secret,
    });
}
