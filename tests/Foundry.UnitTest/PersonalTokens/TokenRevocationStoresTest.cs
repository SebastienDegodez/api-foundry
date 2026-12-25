using System.Globalization;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Data.Sqlite;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>
/// The revocations and the last uses of the personal tokens (A6.4), in files and in SQLite: a revocation reads back on every replica, the
/// first one stays, what cannot be read refuses the token, and the last use is written once an hour whatever the replica.
/// </summary>
public sealed class TokenRevocationStoresTest : IDisposable
{
    private static readonly PersonId Karim = new("https://id.acme.example", "7f3c");
    private static readonly DateTimeOffset Noon = new(2027, 1, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-token-revocation-stores-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_first_revocation_reads_back_on_every_replica_and_stays(string mode)
    {
        ReadablePersonalTokens first = TokensOf(mode), second = TokensOf(mode);
        var (lost, kept) = (Token("a1", "poste de Karim"), Token("b2", "intégration"));
        await first.AddAsync(lost, Stop);
        await first.AddAsync(kept, Stop);

        await first.SaveAsync(kept, Stop);
        await first.SaveAsync(lost.Revoked(new TokenRevocation("Nadia « l'admin »\n", Noon)), Stop);
        await second.SaveAsync(lost.Revoked(new TokenRevocation("Paul", Noon.AddHours(1))), Stop);
        await second.SaveAsync(Token("c3", "jamais créé").Revoked(new TokenRevocation("Paul", Noon)), Stop);

        var expected = new TokenRevocation("Nadia « l'admin »\n", Noon);
        Assert.Equal(expected, (await second.FindAsync(lost.Key.Fingerprint, Stop))!.Revocation);
        Assert.Equal(expected, (await second.FindAsync(lost.Key.Id, Stop))!.Revocation);
        Assert.Equal([(lost.Key, expected), (kept.Key, null)], (await second.AllAsync(Stop)).Select(token => (token.Key, token.Revocation)));
        Assert.Equal([expected, null], (await second.OfAsync(Karim, Stop)).Select(token => token.Revocation));
        Assert.Null(await second.FindAsync(new PersonalTokenId(Guid.NewGuid()), Stop));
    }

    [Theory]
    [InlineData("""{"revoked":"{0}","at":"2027-01-14T12:00:00Z"}""")]
    [InlineData("""{"revoked":"{0}","by":"Nadia","at":"hier"}""")]
    [InlineData("""{"revoked":"{0}","by":"Nadia"}""")]
    [InlineData("""{"revoked":"5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11","by":"Nadia","at":"2027-01-14T12:00:00Z"}""")]
    [InlineData("""{"revoked":true}""")]
    [InlineData("""{"revoked":"one","by":"Nadia","at":"2027-01-14T12:00:00Z"}""")]
    [InlineData("""["revoked"]""")]
    public async Task A_revocation_nobody_can_read_refuses_the_token_rather_than_accept_it(string damage)
    {
        var lost = Token("a1", "poste de Karim");
        var line = damage.Replace("{0}", lost.Key.Id.Text, StringComparison.Ordinal);
        ReadablePersonalTokens file = TokensOf("file"), sqlite = TokensOf("sqlite");
        await file.AddAsync(lost, Stop);
        await sqlite.AddAsync(lost, Stop);
        await File.AppendAllTextAsync(Path.Combine(folder, ".access", "personal-tokens.jsonl"), line + "\n", Stop);
        await SqlAsync("UPDATE personal_tokens SET revocation = '" + line + "'");

        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => file.FindAsync(lost.Key.Fingerprint, Stop));
        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => sqlite.FindAsync(lost.Key.Fingerprint, Stop));

        Assert.Equal(["the token 2 of personal-tokens.jsonl", $"the row {lost.Key.Id.Text} of personal_tokens"],
            told.Select(line => line["Personal tokens are refused while ".Length..line.IndexOf(" cannot be read", StringComparison.Ordinal)]));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_replicas_write_the_last_use_once_an_hour_together_and_never_tell_it_later_than_that(string mode)
    {
        await TokensOf(mode).AddAsync(Token("a1", "poste de Karim"), Stop);
        RememberedTokenUses first = UsesOf(mode), second = UsesOf(mode);
        async Task<DateTimeOffset?> AfterAsync(RememberedTokenUses replica, int minutes)
        {
            await replica.KeepAsync(new TokenUse(new TokenFingerprint("a1"), Noon.AddMinutes(minutes)), Stop);
            return (await second.LastOfAsync([new TokenFingerprint("a1"), new TokenFingerprint("b2")], Stop)).Single().Value;
        }

        Assert.Empty(await first.LastOfAsync([new TokenFingerprint("a1")], Stop));
        Assert.Equal(Noon, await AfterAsync(first, 0));
        Assert.Equal(Noon, await AfterAsync(second, 59));
        // The second replica was refused at 12:59: it does not take it for a use kept, or 13:58 would be told as 12:00.
        Assert.Equal(Noon.AddMinutes(60), await AfterAsync(second, 60));
        Assert.Equal(Noon.AddMinutes(60), await AfterAsync(first, 90));
        Assert.Equal(Noon.AddMinutes(60), await AfterAsync(first, 30));
        Assert.Equal(Noon.AddMinutes(120), await AfterAsync(first, 120));
        Assert.Empty(await first.LastOfAsync([new TokenFingerprint("b2")], Stop));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Uses_of_every_replica_at_once_leave_one_of_them(string mode)
    {
        await TokensOf(mode).AddAsync(Token("a1", "poste de Karim"), Stop);
        var replicas = Enumerable.Range(1, 8).Select(minute => (Uses: UsesOf(mode), Minute: minute)).ToList();

        await Task.WhenAll(replicas.Select(one => Task.Run(() => one.Uses.KeepAsync(new TokenUse(new TokenFingerprint("a1"), Noon.AddMinutes(one.Minute)), Stop), Stop)));

        Assert.InRange((await UsesOf(mode).LastOfAsync([new TokenFingerprint("a1")], Stop)).Single().Value, Noon.AddMinutes(1), Noon.AddMinutes(8));
    }

    [Fact]
    public async Task This_replica_asks_the_storage_nothing_more_until_the_hour_has_passed()
    {
        CountedUses store = new(Noon.AddMinutes(-30));
        RememberedTokenUses uses = new(store);

        foreach (var minute in new[] { 0, 1, 29, 30 })
        {
            await uses.KeepAsync(new TokenUse(new TokenFingerprint("a1"), Noon.AddMinutes(minute)), Stop);
        }

        Assert.Equal([Noon, Noon.AddMinutes(30)], store.Asked);
    }

    [Fact]
    public async Task A_damaged_use_is_not_told_the_operator_reads_which_one_and_the_next_use_takes_its_place()
    {
        var uses = UsesOf("file");
        TokenFingerprint token = new("a1");
        await uses.KeepAsync(new TokenUse(token, Noon), Stop);
        await File.WriteAllTextAsync(Path.Combine(folder, ".access", "personal-token-uses", "a1"), "2027-01", Stop);

        Assert.Empty(await uses.LastOfAsync([token], Stop));
        Assert.Equal("The last use of a personal token is not shown while a1 cannot be read: it holds no instant", Assert.Single(told));

        await UsesOf("file").KeepAsync(new TokenUse(token, Noon.AddMinutes(1)), Stop);
        Assert.Equal(Noon.AddMinutes(1), (await uses.LastOfAsync([token], Stop)).Single().Value);
    }

    [Fact]
    public async Task Uses_nobody_can_reach_close_the_lists_as_the_tokens_do()
    {
        var uses = UsesOf("sqlite");
        await SqlAsync("DROP TABLE personal_tokens");

        await Assert.ThrowsAsync<PersonalTokensUnreadableException>(() => uses.LastOfAsync([new TokenFingerprint("a1")], Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static PersonalToken Token(string fingerprint, string name) => new(
        new TokenKey(new PersonalTokenId(Guid.NewGuid()), new TokenFingerprint(fingerprint)),
        new TokenGrant(new TokenLabel(Karim, TokenName.Named(name)!),
            new TokenTerms(new TokenScope(new TeamSpaceId("checkout"), TokenAbility.Reading), new TokenValidity(Noon, new DateOnly(2027, 2, 11)))));

    private SqliteStateDatabase Sqlite() => new(database ??= SqliteSchema.AppliedIn(folder));

    private ReadablePersonalTokens TokensOf(string mode) => mode == "file"
        ? new ReadablePersonalTokens(new FilePersonalTokens(folder), new FilePersonReadings(folder), told.Add)
        : new ReadablePersonalTokens(new DatabasePersonalTokens(Sqlite()), new DatabasePersonReadings(Sqlite()), told.Add);

    private RememberedTokenUses UsesOf(string mode) => new(mode == "file" ? new FileTokenUses(folder, told.Add) : new DatabaseTokenUses(Sqlite()));

    private async Task SqlAsync(string text)
    {
        await using var connection = Sqlite().Open();
        await using var command = connection.CreateCommand();
        command.CommandText = text;
        await command.ExecuteNonQueryAsync(Stop);
    }

    /// <summary>A storage where another replica kept a use, which counts what it is asked.</summary>
    private sealed class CountedUses(DateTimeOffset kept) : ITokenUseStore
    {
        private DateTimeOffset last = kept;

        public List<DateTimeOffset> Asked { get; } = [];

        public Task<DateTimeOffset?> KeepAsync(TokenUse use, CancellationToken cancellationToken)
        {
            Asked.Add(use.At);
            last = use.Replaces(last) ? use.At : last;
            return Task.FromResult<DateTimeOffset?>(last);
        }

        public Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken) =>
            throw new NotSupportedException(last.ToString(CultureInfo.InvariantCulture));
    }
}
