using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.UnitTest.DeclaredPartners;

/// <summary>
/// The partner companies an administrator declared (FR-603), in the folder the replicas share and in the SQLite database of
/// the instance's state: each declaration reads back as made, with who and when; one identifier, one company and one issuer
/// are kept once, whoever declares first; a line it cannot read is skipped and told; a company the settings seed wins.
/// </summary>
public sealed class PartnerCompanyStoresTest : IDisposable
{
    private static readonly DateTimeOffset Declared = new(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-companies-").FullName;
    private readonly List<string> skipped = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Each_declaration_reads_back_with_who_and_when_and_one_identifier_is_kept_once(string mode)
    {
        var journal = JournalOf(mode);
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");
        var norda = Declaration("Norda Bank", "https://id.nordabank.example");
        var id = new PartnerDeclarationId(Guid.NewGuid());
        Assert.Empty(await journal.ReadAsync(Token));

        await journal.RecordAsync(id, norda, Token);
        await journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), lumen, Token);
        await journal.RecordAsync(id, norda, Token);

        Assert.Equal([lumen, norda], await journal.ReadAsync(Token));
        Assert.Empty(skipped);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_company_or_an_issuer_another_administrator_declared_in_between_is_refused_and_keeps_the_first(string mode)
    {
        var journal = JournalOf(mode);
        var first = Declaration("Lumen Bank", "https://login.lumenbank.example");
        await journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), first, Token);

        var again = await Assert.ThrowsAsync<PartnerCompanyAlreadyDeclaredException>(() =>
            journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("lumen bank", "https://sso.lumenbank.example"), Token));
        var taken = await Assert.ThrowsAsync<PartnerIssuerTakenException>(() =>
            journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("Norda Bank", "https://login.lumenbank.example/"), Token));

        Assert.Equal(("Lumen Bank", "Lumen Bank"), (again.Company, taken.Company));
        Assert.Equal([first], await journal.ReadAsync(Token));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_change_and_a_withdrawal_are_appended_and_read_back_after_the_declaration_once_each(string mode)
    {
        var journal = JournalOf(mode);
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example").Declared;
        var group = lumen.Become(lumen.Portal.Renamed("Lumen Group").MovedTo(PortalAddress.Of("lumen-group")),
            new PartnerFederation(PartnerIssuer.Of("https://sso.lumenbank.example"), PartnerAdministrator.Of("lea.martin@lumenbank.example")));
        PartnerCompanyDecision[] decisions =
        [
            Decided(PartnerCompanyChange.Declaring(lumen), 6), Decided(PartnerCompanyChange.Changing(lumen, group), 7), Decided(PartnerCompanyChange.Withdrawing(group), 8),
        ];

        foreach (var decision in decisions[..2])
        {
            await journal.RecordAsync(decision, Token);
            await journal.RecordAsync(decision, Token);
        }

        var changed = await journal.ReadAsync(Token);
        await journal.RecordAsync(decisions[2], Token);
        await journal.RecordAsync(decisions[2], Token);
        var withdrawn = await journal.ReadAsync(Token);

        Assert.Equal([new PartnerDeclaration(group, decisions[0].By.Trace)], changed);
        Assert.Empty(withdrawn);
        Assert.Equal(decisions, withdrawn.Journal);
        Assert.Empty(skipped);
    }

    // Lumen Bank withdrawn, then declared again: its identifier tells it from the one that had its slug, in both storages.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_company_declared_again_after_its_withdrawal_reads_back_as_another_partnership(string mode)
    {
        var journal = JournalOf(mode);
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example").Declared;
        var withdrawal = Decided(PartnerCompanyChange.Withdrawing(lumen), 7);
        await journal.RecordAsync(Decided(PartnerCompanyChange.Declaring(lumen), 6), Token);
        await journal.RecordAsync(withdrawal, Token);
        var again = lumen.Beginning((await journal.ReadAsync(Token)).Journal);

        await journal.RecordAsync(Decided(PartnerCompanyChange.Declaring(again), 8), Token);

        var known = Assert.Single(await journal.ReadAsync(Token)).Declared;
        Assert.Equal(new PartnerCompanyId("lumen-bank", withdrawal.By.Id.Value), known.Id);
        Assert.NotEqual(lumen.Id, known.Id);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_change_decided_on_what_another_administrator_changed_or_withdrew_in_between_is_refused(string mode)
    {
        var journal = JournalOf(mode);
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example").Declared;
        var moved = lumen.Become(lumen.Portal.MovedTo(PortalAddress.Of("lumen-group")), lumen.Federation);
        await journal.RecordAsync(Decided(PartnerCompanyChange.Declaring(lumen), 6), Token);
        await journal.RecordAsync(Decided(PartnerCompanyChange.Changing(lumen, moved), 7), Token);

        await Assert.ThrowsAsync<PartnerCompanyChangedException>(() => journal.RecordAsync(Decided(PartnerCompanyChange.Withdrawing(lumen), 8), Token));
        await journal.RecordAsync(Decided(PartnerCompanyChange.Withdrawing(moved), 9), Token);
        var gone = await Assert.ThrowsAsync<PartnerCompanyChangedException>(() => journal.RecordAsync(Decided(PartnerCompanyChange.Changing(moved, lumen), 10), Token));

        Assert.Equal("Lumen Bank", gone.Company);
        Assert.Equal(3, (await journal.ReadAsync(Token)).Journal.Count());
    }

    [Fact]
    public async Task A_change_or_a_withdrawal_of_no_company_there_is_and_a_kind_it_does_not_know_are_skipped_and_told()
    {
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        const string Rest = "\"name\":\"Lumen Bank\",\"issuer\":\"https://login.lumenbank.example\",\"administrator\":\"marc.roy@lumenbank.example\",\"by\":\"Nadia\",\"at\":\"2027-01-06T10:00:00Z\"}";
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "partner-companies.jsonl"), string.Join('\n',
            "{\"id\":\"00000000000000000000000000000001\",\"kind\":\"change\",\"company\":\"lumen-bank\",\"address\":\"lumen-bank\"," + Rest,
            "{\"id\":\"00000000000000000000000000000002\",\"kind\":\"withdrawal\",\"company\":\"lumen-bank\",\"by\":\"Nadia\",\"at\":\"2027-01-06T10:00:00Z\"}",
            "{\"id\":\"00000000000000000000000000000003\",\"company\":\"lumen-bank\"," + Rest,
            "{\"id\":\"00000000000000000000000000000004\",\"company\":\"lumen-bank\"," + Rest,
            "{\"id\":\"00000000000000000000000000000005\",\"kind\":\"merge\",\"company\":\"lumen-bank\"," + Rest,
            "{\"id\":\"00000000000000000000000000000006\",\"kind\":\"change\",\"company\":\"lumen-bank\",\"address\":\"Lumen Bank\"," + Rest) + "\n", Token);

        var known = await JournalOf("file").ReadAsync(Token);

        Assert.Equal([Declaration("Lumen Bank", "https://login.lumenbank.example")], known);
        Assert.Single(known.Journal);
        Assert.Equal(5, skipped.Count);
    }

    // A crash tore the last line: the next decision is a line of its own, and is read.
    [Fact]
    public async Task A_decision_after_a_torn_line_starts_its_own_line()
    {
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "partner-companies.jsonl"), "{\"id\":\"0000", Token);
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");

        await JournalOf("file").RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), lumen, Token);

        Assert.Equal([lumen], await JournalOf("file").ReadAsync(Token));
    }

    [Fact]
    public async Task A_line_it_cannot_read_is_skipped_and_told()
    {
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "partner-companies.jsonl"), string.Join('\n',
            "{ not json",
            "null",
            """{"company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"00000000000000000000000000000001","company":"Lumen Bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"00000000000000000000000000000002","company":"lumen-bank","name":" ","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"00000000000000000000000000000003","company":"lumen-bank","name":"Lumen Bank","issuer":"a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"00000000000000000000000000000004","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"00000000000000000000000000000005","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":" ","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"00000000000000000000000000000006","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"06/01/2027"}""",
            """{"id":"00000000000000000000000000000007","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia"}""",
            """{"id":"6f1c2c4c8d5a4b0c9e7f3a2b1c0d9e8f","company":"norda-bank","name":"Norda Bank","issuer":"https://id.nordabank.example","administrator":"marc.roy@lumenbank.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""") + "\n", Token);

        Assert.Equal([Declaration("Norda Bank", "https://id.nordabank.example")], await JournalOf("file").ReadAsync(Token));
        Assert.Equal(10, skipped.Count);
    }

    // A row the database cannot read is told, and keeps out no company: only the lines that can be read decide.
    [Fact]
    public async Task A_row_the_database_cannot_read_is_told_and_keeps_no_declaration_out()
    {
        var database = SqliteSchema.AppliedIn(folder);
        SqliteSchema.Execute(database, "INSERT INTO partner_companies (id, company, issuer, line) VALUES ('1', 'lumen-bank', 'https://a.example', '{ torn')");
        var journal = new DatabasePartnerCompanyJournal(new SqliteStateDatabase(database), skipped.Add);

        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");

        await journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), lumen, Token);

        Assert.Equal([lumen], await journal.ReadAsync(Token));
        Assert.Equal(2, skipped.Count);
    }

    // A file read once is only ever appended to: gone, its volume is, and the companies it held are not « none ».
    [Fact]
    public async Task A_file_gone_after_it_was_read_is_an_error_never_an_empty_list_and_an_emptied_one_is_empty()
    {
        var file = Path.Combine(folder, ".catalogue", "partner-companies.jsonl");
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");
        await JournalOf("file").RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), lumen, Token);
        var journal = JournalOf("file");
        Assert.Equal([lumen], await journal.ReadAsync(Token));

        File.Move(file, file + ".away");
        await Assert.ThrowsAsync<FileNotFoundException>(() => journal.ReadAsync(Token));
        File.Move(file + ".away", file);
        Assert.Equal([lumen], await journal.ReadAsync(Token));
        await File.WriteAllTextAsync(file, string.Empty, Token);

        Assert.Empty(await journal.ReadAsync(Token));
    }

    // Only a file that is not there holds no company: one that cannot be opened (a folder in its place, an access refused) is an
    // error, even for a replica that never read it.
    [Fact]
    public async Task A_file_that_cannot_be_opened_is_an_error_never_an_empty_list()
    {
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue", "partner-companies.jsonl"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => JournalOf("file").ReadAsync(Token));
    }

    // The addresses anyone may ask have the storage read once a second at most, one reading serving all those who ask meanwhile.
    [Fact]
    public async Task The_companies_read_a_moment_ago_are_read_again_after_a_second_or_a_declaration()
    {
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");
        var norda = Declaration("Norda Bank", "https://id.nordabank.example");
        var clock = new FakeTimeProvider();
        var elsewhere = JournalOf("file");
        using var known = new KnownPartnerCompanies([], JournalOf("file"), clock);
        Assert.Empty(await known.ReadRecentAsync(Token));

        await elsewhere.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), lumen, Token);
        clock.Advance(TimeSpan.FromMilliseconds(999));
        var recent = await known.ReadRecentAsync(Token);
        var anew = await known.ReadAsync(Token);
        clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.Empty(recent);
        Assert.Equal([lumen], anew);
        Assert.Equal([lumen], await known.ReadRecentAsync(Token));
        await known.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), norda, Token);
        Assert.Equal([lumen, norda], await known.ReadRecentAsync(Token));
    }

    // However long it lasts, one reading serves all those who wait for it; the one who leaves takes no one along: the next reads.
    [Fact]
    public async Task One_reading_serves_all_those_who_wait_and_the_one_who_leaves_leaves_it_to_the_next()
    {
        var clock = new FakeTimeProvider();
        var slow = new SlowJournal();
        using var known = new KnownPartnerCompanies([], slow, clock);
        using var leaving = new CancellationTokenSource();

        var left = known.ReadRecentAsync(leaving.Token);
        var others = Enumerable.Range(0, 20).Select(_ => known.ReadRecentAsync(Token)).ToList();
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => left);
        clock.Advance(TimeSpan.FromSeconds(5));
        slow.Answer.SetResult(PartnerCompanies.None);

        Assert.All(await Task.WhenAll(others), Assert.Empty);
        Assert.Equal(2, slow.Reads);
    }

    [Fact]
    public async Task A_reading_that_fails_fails_all_those_who_wait_and_is_made_again_a_second_later()
    {
        var clock = new FakeTimeProvider();
        var failing = new SlowJournal();
        using var known = new KnownPartnerCompanies([], failing, clock);

        var asked = Enumerable.Range(0, 20).Select(_ => known.ReadRecentAsync(Token)).ToList();
        failing.Answer.SetException(new IOException("The disk is gone"));

        foreach (var one in asked)
        {
            Assert.IsType<IOException>((await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => one)).InnerException);
        }

        Assert.Equal(1, failing.Reads);
        clock.Advance(TimeSpan.FromSeconds(1));
        await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => known.ReadRecentAsync(Token));
        Assert.Equal(2, failing.Reads);
    }

    // A database that does not answer in time gives up by itself: the one who asked did not leave.
    [Fact]
    public async Task A_reading_that_times_out_is_a_failure_too()
    {
        var late = new SlowJournal();
        late.Answer.SetCanceled(Token);
        using var known = new KnownPartnerCompanies([], late, new FakeTimeProvider());

        await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => known.ReadRecentAsync(Token));
    }

    // At most a hundred requests wait at once, whoever asks: the next one is told to come back, and those who waited leave their
    // place, answered or not.
    [Fact]
    public async Task Past_a_hundred_requests_that_wait_the_next_one_is_told_to_come_back()
    {
        var clock = new FakeTimeProvider();
        var slow = new SlowJournal();
        using var known = new KnownPartnerCompanies([], slow, clock);
        using var leaving = new CancellationTokenSource();
        var waiting = Enumerable.Range(0, 99).Select(_ => known.ReadRecentAsync(Token)).ToList();
        var left = known.ReadRecentAsync(leaving.Token);

        var refused = await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => known.ReadRecentAsync(Token).WaitAsync(TimeSpan.FromSeconds(5), Token));
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => left);
        waiting.Add(known.ReadRecentAsync(Token));
        slow.Answer.SetResult(PartnerCompanies.None);

        Assert.Null(refused.InnerException);
        Assert.All(await Task.WhenAll(waiting), Assert.Empty);
        Assert.Equal(1, slow.Reads);
    }

    // A replica that declared the first company never read the file: gone, it is gone all the same.
    [Fact]
    public async Task A_file_gone_after_it_was_written_is_an_error_too()
    {
        var journal = JournalOf("file");
        await journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("Lumen Bank", "https://login.lumenbank.example"), Token);

        File.Delete(Path.Combine(folder, ".catalogue", "partner-companies.jsonl"));

        await Assert.ThrowsAsync<FileNotFoundException>(() => journal.ReadAsync(Token));
    }

    [Theory]
    [InlineData("Lumen Bank", "https://sso.lumenbank.example")]
    [InlineData("Orion Credit", "https://login.lumenbank.example")]
    public async Task A_company_seeded_since_wins_over_the_declaration_of_the_same_company_or_issuer(string seededName, string seededIssuer)
    {
        var journal = JournalOf("file");
        await journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("Lumen Bank", "https://login.lumenbank.example"), Token);
        var norda = Declaration("Norda Bank", "https://id.nordabank.example");
        var seeded = Declaration(seededName, seededIssuer) with { Trace = null };
        using var known = new KnownPartnerCompanies([seeded], journal, TimeProvider.System);

        await known.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), norda, Token);

        Assert.Equal([.. new[] { seeded, norda }.OrderBy(company => company.Declared.Company.Name, StringComparer.Ordinal)], await known.ReadAsync(Token));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    private IPartnerCompanyJournalGateway JournalOf(string mode) => mode == "file"
        ? new FilePartnerCompanyJournal(folder, skipped.Add)
        : new DatabasePartnerCompanyJournal(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)), skipped.Add);

    private static PartnerDeclaration Declaration(string name, string issuer) => new(
        new FederatedCompany(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of("marc.roy@lumenbank.example"))),
        new PartnerDecisionTrace(new PartnerDecider("Nadia"), Declared));

    private static PartnerCompanyDecision Decided(PartnerCompanyChange change, int day) => new(change,
        new PartnerSignature(new PartnerDeclarationId(Guid.NewGuid()), new PartnerDecisionTrace(new PartnerDecider("Nadia"), new DateTimeOffset(2027, 1, day, 10, 0, 0, TimeSpan.Zero))));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>A journal whose readings last until the test answers them, counted.</summary>
    private sealed class SlowJournal : IPartnerCompanyJournalGateway
    {
        public TaskCompletionSource<PartnerCompanies> Answer { get; } = new();

        public int Reads { get; private set; }

        public Task<PartnerCompanies> ReadAsync(CancellationToken cancellationToken)
        {
            Reads++;
            return Answer.Task.WaitAsync(cancellationToken);
        }

        public Task RecordAsync(PartnerCompanyDecision decision, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
