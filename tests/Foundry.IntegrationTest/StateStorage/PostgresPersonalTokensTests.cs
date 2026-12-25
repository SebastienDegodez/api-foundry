using System.Security.Claims;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The personal tokens (A6.1, A6.3) in the PostgreSQL database every replica shares, its schema applied from the chart's schema project: a
/// token created on one replica is known on another by its fingerprint, all the database holds of it, and the most recent reading of a
/// person wins whichever replica writes it last.
/// </summary>
public sealed class PostgresPersonalTokensTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly PersonId Karim = new("https://id.acme.example", "7f3c");

    [Fact]
    public async Task A_token_created_on_one_replica_is_known_on_the_other_by_its_fingerprint_alone()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        var text = PersonalTokenText.Of(System.Security.Cryptography.RandomNumberGenerator.GetBytes(PersonalTokenText.RandomBytes));
        var token = new PersonalToken(
            new TokenKey(new PersonalTokenId(Guid.NewGuid()), text.Fingerprint()),
            new TokenGrant(new TokenLabel(Karim, TokenName.Named("poste de Karim")!),
                new TokenTerms(new TokenScope(new TeamSpaceId("checkout"), TokenAbility.Reading), new TokenValidity(At(12), new DateOnly(2027, 2, 11)))));

        await first.GetRequiredService<IPersonalTokenRepository>().AddAsync(token, Stop);

        var tokens = second.GetRequiredService<IPersonalTokenRepository>();
        var found = await tokens.FindAsync(text.Fingerprint(), Stop);
        Assert.Equal((token.Key, token.Grant), (found!.Key, found.Grant));
        Assert.Equal(token.Key, Assert.Single(await tokens.OfAsync(Karim, Stop)).Key);
        Assert.Null(await tokens.FindAsync(new TokenFingerprint("a1"), Stop));
        var kept = await postgres.ExecuteAsync(database, "SELECT t::text FROM personal_tokens t UNION ALL SELECT p::text FROM personal_token_people p");
        Assert.Contains("poste de Karim", kept, StringComparison.Ordinal);
        Assert.DoesNotContain(text.Reveal()["foundry_pat_".Length..], kept, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_most_recent_reading_wins_when_replicas_keep_them_at_once()
    {
        var database = await postgres.AppliedDatabaseAsync();
        await using var first = Replica(postgres.SecretOf(database));
        await using var second = Replica(postgres.SecretOf(database));
        IPersonReadingsGateway[] replicas = [first.GetRequiredService<IPersonReadingsGateway>(), second.GetRequiredService<IPersonReadingsGateway>()];

        await Task.WhenAll(Enumerable.Range(1, 20).Reverse().Select(day => replicas[day % 2].KeepAsync(Reading(day), Stop)));

        Assert.Equal(At(20), (await replicas[0].FindAsync(Karim, Stop))!.ReadAt);
        Assert.Equal(At(20), (await replicas[1].FindAsync(Karim, Stop))!.ReadAt);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static DateTimeOffset At(int day) => new(2027, 1, day, 9, 0, 0, TimeSpan.Zero);

    private static PersonReading Reading(int day) => new(new IdentifiedPerson(Karim, new PersonStanding("karim", [GroupName.Named("checkout")!])), At(day));

    private static ServiceProvider Replica(string secret)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        return new ServiceCollection().AddAccessModule(configuration).AddPersonalTokensModule(configuration, _ => new ClaimsPrincipal(), _ => null).BuildServiceProvider();
    }
}
