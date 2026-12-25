using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>
/// The personal tokens and the last readings of their people (A6.1, A6.3), in files and in SQLite: a token reads back on every replica by
/// its fingerprint, the most recent reading wins whatever the order, nothing is kept of someone without token, and a storage that cannot
/// be read accepts nobody.
/// </summary>
public sealed class PersonalTokenStoresTest : IDisposable
{
    private static readonly PersonId Karim = new("https://id.acme.example", "7f3c");
    private static readonly PersonId Lina = new("https://api.github.com/", "7f3c");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-personal-token-stores-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_token_reads_back_as_created_by_its_fingerprint_on_every_replica(string mode)
    {
        ReadablePersonalTokens first = StoreOf(mode), second = StoreOf(mode);
        var (mine, other) = (Token(Karim, "a1", "poste de Karim"), Token(Lina, "b2", "poste de Lina"));

        await first.AddAsync(mine, Stop);
        await second.AddAsync(other, Stop);
        await second.AddAsync(Token(Karim, "c3", "intégration"), Stop);

        var found = await second.FindAsync(new TokenFingerprint("a1"), Stop);
        Assert.Equal((mine.Key, mine.Grant), (found!.Key, found.Grant));
        Assert.Null(await first.FindAsync(new TokenFingerprint("A1"), Stop));
        Assert.Equal(["poste de Karim", "intégration"], (await first.OfAsync(Karim, Stop)).Select(token => token.Grant.Label.Name.Value));
        Assert.Equal(["poste de Lina"], (await first.OfAsync(Lina, Stop)).Select(token => token.Grant.Label.Name.Value));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_most_recent_reading_wins_whatever_the_order_the_replicas_keep_them_in(string mode)
    {
        ReadablePersonalTokens first = StoreOf(mode), second = StoreOf(mode);

        await first.KeepAsync(Reading(Karim, 3, "checkout", "paiements"), Stop);
        await second.RefreshAsync(Reading(Karim, 5, "checkout"), Stop);
        await first.KeepAsync(Reading(Karim, 4, "checkout", "paiements"), Stop);
        await first.RefreshAsync(Reading(Karim, 4, "checkout", "paiements"), Stop);

        var kept = await first.FindAsync(Karim, Stop);
        Assert.Equal(Reading(Karim, 5).ReadAt, kept!.ReadAt);
        Assert.Equal(Karim, kept.Person.Id);
        Assert.Equal("karim", kept.Person.Standing.Login);
        Assert.Equal([GroupName.Named("checkout")!, PersonEmail.Named("karim@acme.example")!], kept.Person.Standing.Holders);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_more_recent_reading_made_before_anything_was_kept_wins_when_it_comes_again_on_any_replica(string mode)
    {
        ReadablePersonalTokens first = StoreOf(mode), second = StoreOf(mode);
        foreach (var (person, again) in new[] { (Karim, first), (Lina, second) })
        {
            await again.RefreshAsync(Reading(person, 5, "checkout"), Stop);
            await first.KeepAsync(Reading(person, 3, "checkout", "paiements"), Stop);
            await again.RefreshAsync(Reading(person, 5, "checkout"), Stop);

            Assert.Equal(Reading(person, 5).ReadAt, (await second.FindAsync(person, Stop))!.ReadAt);
        }
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Readings_kept_at_once_leave_the_most_recent_one(string mode)
    {
        var replicas = Enumerable.Range(1, 12).Select(day => (Store: StoreOf(mode), Day: day)).ToList();

        await Task.WhenAll(replicas.Select(one => Task.Run(() => one.Store.KeepAsync(Reading(Karim, one.Day), Stop), Stop)));

        Assert.Equal(Reading(Karim, 12).ReadAt, (await StoreOf(mode).FindAsync(Karim, Stop))!.ReadAt);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Nothing_is_kept_of_someone_who_created_no_token(string mode)
    {
        var store = StoreOf(mode);

        await store.RefreshAsync(Reading(Lina, 5), Stop);

        Assert.Null(await store.FindAsync(Lina, Stop));
    }

    [Theory]
    [InlineData("{\"id\":\"not one\"}\n")]
    [InlineData("{\"id\":\"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11\",\"fingerprint\":\"a1\",\"issuer\":\"https://id.acme.example\",\"subject\":\"7f3c\",\"name\":\"poste\",\"space\":\"checkout\",\"permission\":\"everything\",\"createdAt\":\"2027-01-12T09:00:00Z\",\"lastDay\":\"2027-02-11\"}\n")]
    [InlineData("not json\n")]
    [InlineData("{\"id\":\"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11\",\"fingerprint\":\"a1\",\"subject\":\"7f3c\",\"name\":\"poste\",\"space\":\"checkout\",\"permission\":\"reading\",\"createdAt\":\"2027-01-12T09:00:00Z\",\"lastDay\":\"2027-02-11\"}\n")]
    public async Task A_line_nobody_can_read_accepts_no_token_and_the_operator_is_told_once(string damage)
    {
        var store = StoreOf("file");
        await store.AddAsync(Token(Karim, "a1", "poste de Karim"), Stop);
        await File.AppendAllTextAsync(Path.Combine(folder, ".access", "personal-tokens.jsonl"), damage, Stop);

        var journal = Path.Combine(folder, ".access", "personal-tokens.jsonl");
        var kept = await File.ReadAllTextAsync(journal, Stop);

        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => store.FindAsync(new TokenFingerprint("a1"), Stop));
        Assert.Null(await store.FindAsync(Karim, Stop));
        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => store.OfAsync(Karim, Stop));
        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => store.AddAsync(Token(Karim, "b2", "intégration"), Stop));

        Assert.Equal(kept, await File.ReadAllTextAsync(journal, Stop));

        Assert.StartsWith("Personal tokens are refused while the token 2 of personal-tokens.jsonl cannot be read: ", Assert.Single(told), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{\"subject\":\"7f3c\"")]
    [InlineData("{\"issuer\":\"https://id.acme.example\",\"subject\":\"7f3c\",\"login\":\"karim\",\"readAt\":\"2027-01-12T09:00:00Z\"}")]
    [InlineData("{\"issuer\":\"https://id.acme.example\",\"subject\":\"7f3c\",\"login\":\"karim\",\"groups\":[],\"readAt\":\"yesterday\"}")]
    [InlineData("{\"subject\":\"7f3c\",\"login\":\"karim\",\"groups\":[],\"readAt\":\"2027-01-12T09:00:00Z\"}")]
    public async Task A_damaged_reading_gives_no_group_until_the_person_signs_in_again(string damage)
    {
        var store = StoreOf("file");
        await store.KeepAsync(Reading(Karim, 3, "checkout"), Stop);
        await File.WriteAllTextAsync(Assert.Single(Directory.GetFiles(Path.Combine(folder, ".access", "personal-token-people"))), damage, Stop);

        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => store.FindAsync(Karim, Stop));
        await store.RefreshAsync(Reading(Karim, 4, "checkout"), Stop);

        Assert.Equal(Reading(Karim, 4).ReadAt, (await store.FindAsync(Karim, Stop))!.ReadAt);
    }

    [Fact]
    public async Task The_same_reading_is_written_once()
    {
        CountedReadings counted = new();
        ReadablePersonalTokens store = new(null!, counted);

        await store.RefreshAsync(Reading(Karim, 3), Stop);
        await store.RefreshAsync(Reading(Karim, 3), Stop);
        await store.RefreshAsync(Reading(Karim, 2), Stop);
        await store.RefreshAsync(Reading(Lina, 3), Stop);
        await store.RefreshAsync(Reading(Karim, 4), Stop);

        Assert.Equal(3, counted.Refreshed);
    }

    [Fact]
    public async Task Each_person_refreshes_their_own_reading_alone_and_a_partner_none()
    {
        CountedReadings counted = new();
        var ofKarim = new RefreshPersonReadingCommand(Karim);

        await new RefreshPersonReadingUseCase(counted, new WebPageOf(Reading(Lina, 3)), SignedInUser.MemberOf("checkout")).HandleAsync(ofKarim, Stop);
        await Assert.ThrowsAsync<NotAnInternalUserException>(() =>
            new RefreshPersonReadingUseCase(counted, new WebPageOf(Reading(Karim, 3)), PartnerUser.Of("lumen-bank")).HandleAsync(ofKarim, Stop));
        Assert.Equal(0, counted.Refreshed);

        await new RefreshPersonReadingUseCase(counted, new WebPageOf(Reading(Karim, 3)), SignedInUser.MemberOf("checkout")).HandleAsync(ofKarim, Stop);
        Assert.Equal(1, counted.Refreshed);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static PersonalToken Token(PersonId person, string fingerprint, string name) => new(
        new TokenKey(new PersonalTokenId(Guid.NewGuid()), new TokenFingerprint(fingerprint)),
        new TokenGrant(new TokenLabel(person, TokenName.Named(name)!),
            new TokenTerms(new TokenScope(new TeamSpaceId("checkout"), TokenAbility.Generation), new TokenValidity(new DateTimeOffset(2027, 1, 12, 9, 0, 0, 123, TimeSpan.Zero), new DateOnly(2027, 2, 11)))));

    private static PersonReading Reading(PersonId person, int day, params string[] groups) => new(
        new IdentifiedPerson(person, new PersonStanding("karim", [.. groups.Select(GroupName.Named).OfType<RoleHolder>(), PersonEmail.Named("karim@acme.example")!])),
        new DateTimeOffset(2027, 1, day, 9, 0, 0, TimeSpan.Zero));

    private ReadablePersonalTokens StoreOf(string mode)
    {
        if (mode == "file")
        {
            return new ReadablePersonalTokens(new FilePersonalTokens(folder), new FilePersonReadings(folder), told.Add);
        }

        database ??= SqliteSchema.AppliedIn(folder);
        return new ReadablePersonalTokens(new DatabasePersonalTokens(new SqliteStateDatabase(database)), new DatabasePersonReadings(new SqliteStateDatabase(database)), told.Add);
    }

    private sealed class WebPageOf(PersonReading reading) : IPersonSignedIn
    {
        public PersonReading? Read() => reading;
    }

    private sealed class CountedReadings : IPersonReadingsGateway
    {
        public int Refreshed { get; private set; }

        public Task<PersonReading?> FindAsync(PersonId person, CancellationToken cancellationToken) => Task.FromResult<PersonReading?>(null);

        public Task KeepAsync(PersonReading reading, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<bool> RefreshAsync(PersonReading reading, CancellationToken cancellationToken)
        {
            Refreshed++;
            return Task.FromResult(true);
        }
    }
}
