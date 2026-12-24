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
/// are kept once, whoever declares first; a line that cannot be applied closes the company it names, or fails the reading; a
/// company the settings seed wins.
/// </summary>
public sealed class PartnerCompanyStoresTest : IDisposable
{
    private static readonly DateTimeOffset Declared = new(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-partner-companies-").FullName;
    private readonly List<string> skipped = [];
    private string? database;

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

    // #884: one line holds the declaration of a file, its address apart from its slug, and what it proposes, even nothing.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task An_import_reads_back_with_its_address_and_the_openings_it_proposes_once(string mode)
    {
        var journal = JournalOf(mode);
        var (_, federation) = Declaration("Lumen Bank", "https://login.lumenbank.example").Declared;
        var lumen = new FederatedCompany(PartnerCompany.At(new PartnerCompanyId("lumen-bank"), "Lumen Group", PortalAddress.Of("lumen-group")), federation);
        var (_, signed) = Decided(PartnerCompanyChange.Declaring(lumen), 6);
        var opening = new ProposedOpening(new ApiName("acme-payments"), ApiOwner.Of([new TeamSpaceId("payments-team"), new TeamSpaceId("billing-team")]));
        var bare = Decided(PartnerCompanyChange.Declaring(Declaration("Norda Bank", "https://id.nordabank.example").Declared), 7);

        await journal.RecordAsync(new PartnerCompanyImport(PartnerCompanyChange.Declaring(lumen), signed, ProposedOpenings.Of([opening])), Token);
        await journal.RecordAsync(new PartnerCompanyImport(PartnerCompanyChange.Declaring(lumen), signed, ProposedOpenings.None), Token);
        await journal.RecordAsync(new PartnerCompanyImport(bare.Change, bare.By, ProposedOpenings.None), Token);

        var known = await journal.ReadAsync(Token);
        Assert.Equal([lumen, bare.Change.Known], known.Select(declaration => declaration.Declared));
        Assert.Equal([opening], known.Journal.ProposedTo(lumen.Id));
        Assert.Equal([1, 0], known.Journal.Cast<PartnerCompanyImport>().Select(import => import.Proposed.Count()));
        Assert.Empty(skipped);
    }

    // A declaration typed keeps the line it had before the imports: an older Foundry reads it.
    [Fact]
    public async Task A_declaration_typed_says_neither_its_address_nor_an_opening()
    {
        await JournalOf("file").RecordAsync(new PartnerDeclarationId(new Guid("00000000-0000-0000-0000-000000000001")), Declaration("Lumen Bank", "https://login.lumenbank.example"), Token);

        var line = await File.ReadAllTextAsync(JournalFile, Token);
        Assert.Equal(["id", "company", "by", "at", "name", "issuer", "administrator"], System.Text.Json.Nodes.JsonNode.Parse(line)!.AsObject().Select(member => member.Key));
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

    // An access that cannot be told is no access: whatever the line that cannot be applied was, a withdrawal, a change or a kind of
    // a later version, the company it names is closed, and no other.
    [Theory]
    [MemberData(nameof(LinesNothingCanApply))]
    public async Task A_line_that_cannot_be_applied_closes_the_company_it_names_and_no_other(string mode, string line)
    {
        await KeepAsync(mode, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://old.lumenbank.example"), DeclarationLine(2, "norda-bank", "Norda Bank", "https://id.nordabank.example"), line);

        var known = await JournalOf(mode).ReadAsync(Token);

        Assert.Equal([Declaration("Norda Bank", "https://id.nordabank.example")], known);
        Assert.Contains("lumen-bank", Assert.Single(skipped), StringComparison.Ordinal);
        Assert.Equal("Lumen Bank", known.NameOf(new PartnerCompanyId("lumen-bank")));
    }

    [Theory]
    [MemberData(nameof(ImportsNothingCanApply))]
    public async Task An_import_that_cannot_be_applied_leaves_its_company_closed(string mode, string line)
    {
        await KeepAsync(mode, DeclarationLine(2, "norda-bank", "Norda Bank", "https://id.nordabank.example"), line);

        Assert.Equal([Declaration("Norda Bank", "https://id.nordabank.example")], await JournalOf(mode).ReadAsync(Token));
        Assert.Contains("lumen-bank", Assert.Single(skipped), StringComparison.Ordinal);
    }

    // Closed, the company stays so for the lines about it that follow; a new declaration is another partnership, which has neither
    // the issuer, nor the administrator, nor the openings of the one before.
    [Theory]
    [MemberData(nameof(LinesNothingCanApply))]
    public async Task A_company_closed_stays_so_until_it_is_declared_again_and_is_then_another_partnership(string mode, string line)
    {
        await KeepAsync(mode, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://old.lumenbank.example"), line,
            ChangeLine(8, "lumen-bank", "https://other.lumenbank.example"));
        var closed = await JournalOf(mode).ReadAsync(Token);
        var lumen = Declaration("Lumen Bank", "https://new.lumenbank.example");

        await JournalOf(mode).RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), lumen, Token);
        var (first, again) = (Assert.Single(await JournalOf(mode).ReadAsync(Token)), Assert.Single(await JournalOf(mode).ReadAsync(Token)));

        Assert.Empty(closed);
        Assert.Equal(("lumen-bank", "https://new.lumenbank.example"), (again.Declared.Id.Value, again.Declared.Issuer.Value));
        Assert.NotNull(again.Declared.Id.After);
        Assert.Equal(first, again);
    }

    // The same damaged line twice is two ends: the partnership declared between them does not come back after the second one.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Two_closings_by_the_same_line_never_give_a_partnership_back(string mode)
    {
        const string Damaged = """{"id":"00000000000000000000000000000009","kind":"merge","company":"lumen-bank"}""";
        await KeepAsync(mode, Damaged, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://a.example"));
        var between = Assert.Single(await JournalOf(mode).ReadAsync(Token)).Declared.Id;
        await KeepAsync(mode, Damaged, DeclarationLine(2, "lumen-bank", "Lumen Bank", "https://a.example"));

        Assert.NotEqual(between, Assert.Single(await JournalOf(mode).ReadAsync(Token)).Declared.Id);
    }

    // A company that took the former address of the one closed keeps it, and each of the companies has an address to show: the
    // administrator still reads the list, and withdraws.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task An_address_taken_after_a_withdrawal_that_cannot_be_read_leaves_the_administrator_the_list_and_the_withdrawal(string mode)
    {
        await KeepAsync(mode, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://a.example"), Withdrawal(2, "lumen-bank", "06/01/2027"),
            DeclarationLine(3, "norda-bank", "Norda Bank", "https://id.nordabank.example"), ChangeLine(4, "norda-bank", "https://id.nordabank.example", "lumen-bank"));
        var known = await JournalOf(mode).ReadAsync(Token);

        var norda = Assert.Single(known).Declared;
        await JournalOf(mode).RecordAsync(Decided(PartnerCompanyChange.Withdrawing(norda), 9), Token);

        Assert.Equal(("norda-bank", "lumen-bank"), (norda.Id.Value, known.AddressOf(norda).Value));
        Assert.Empty(await JournalOf(mode).ReadAsync(Token));
    }

    // Two companies never have one issuer or one address, whatever a hand wrote in the journal: the later line closes its company.
    [Theory]
    [InlineData("file", "https://login.lumenbank.example", "norda-bank")]
    [InlineData("sqlite", "https://id.nordabank.example", "lumen-bank")]
    public async Task A_line_that_gives_a_company_what_another_one_has_closes_it(string mode, string issuer, string address)
    {
        await KeepAsync(mode, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://login.lumenbank.example"), DeclarationLine(2, "norda-bank", "Norda Bank", "https://id.nordabank.example"),
            ChangeLine(3, "norda-bank", issuer, address));

        Assert.Equal([Declaration("Lumen Bank", "https://login.lumenbank.example")], await JournalOf(mode).ReadAsync(Token));
    }

    // A change written twice would undo the one made in between.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_line_of_an_identifier_already_kept_closes_its_company(string mode)
    {
        await KeepAsync(mode, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://a.example"), ChangeLine(2, "lumen-bank", "https://b.example"));
        Assert.Equal("https://b.example", Assert.Single(await JournalOf(mode).ReadAsync(Token)).Declared.Issuer.Value);

        await KeepAsync(mode, ChangeLine(3, "lumen-bank", "https://c.example"), ChangeLine(2, "lumen-bank", "https://b.example").Replace("{", "{ ", StringComparison.Ordinal));

        Assert.Empty(await JournalOf(mode).ReadAsync(Token));
    }

    // Whom it is about cannot be told: no company may be answered for, nor any decision be made.
    [Theory]
    [MemberData(nameof(LinesThatNameNoCompany))]
    public async Task A_line_that_names_no_company_fails_the_reading_and_the_decisions(string mode, string line)
    {
        await KeepAsync(mode, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://a.example"), line, DeclarationLine(2, "norda-bank", "Norda Bank", "https://id.nordabank.example"));

        await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => JournalOf(mode).ReadAsync(Token));
        await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() =>
            JournalOf(mode).RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("Orion Credit", "https://sso.orion.example"), Token));

        Assert.Equal(2, skipped.Count);
    }

    // A crash tore the last line, whose decision was never acknowledged: it is skipped, whatever it was, and the next decision
    // takes its place.
    [Theory]
    [InlineData("{\"id\":\"0000")]
    [InlineData("{\"id\":\"00000000000000000000000000000002\",\"kind\":\"withdrawal\",\"company\":\"lumen-bank\",\"by\":\"Na")]
    public async Task A_line_torn_by_a_crash_is_skipped_and_the_next_decision_takes_its_place(string torn)
    {
        await KeepAsync("file", DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://login.lumenbank.example"));
        await File.AppendAllTextAsync(JournalFile, torn, Token);
        var (lumen, norda) = (Declaration("Lumen Bank", "https://login.lumenbank.example"), Declaration("Norda Bank", "https://id.nordabank.example"));
        var read = await JournalOf("file").ReadAsync(Token);

        await JournalOf("file").RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), norda, Token);

        Assert.Equal([lumen], read);
        Assert.Equal([lumen, norda], await JournalOf("file").ReadAsync(Token));
        Assert.Equal(2, (await File.ReadAllLinesAsync(JournalFile, Token)).Length);
        Assert.Equal(2, skipped.Count);
    }

    // Only the line break is missing: the decision is whole, and the next one starts a line of its own.
    [Fact]
    public async Task A_last_line_whole_without_its_line_break_is_read_and_kept()
    {
        var (lumen, norda) = (Declaration("Lumen Bank", "https://login.lumenbank.example"), Declaration("Norda Bank", "https://id.nordabank.example"));
        await KeepAsync("file");
        await File.WriteAllTextAsync(JournalFile, DeclarationLine(1, "lumen-bank", "Lumen Bank", "https://login.lumenbank.example"), Token);

        await JournalOf("file").RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), norda, Token);

        Assert.Equal([lumen, norda], await JournalOf("file").ReadAsync(Token));
        Assert.Empty(skipped);
    }

    // A database keeps a row whole or not at all: none is torn.
    [Fact]
    public async Task A_row_that_is_no_json_fails_the_reading_even_the_last_one()
    {
        await KeepAsync("sqlite", "{ torn");

        await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => JournalOf("sqlite").ReadAsync(Token));
    }

    // A file read once is only ever appended to: gone, its volume is, and the companies it held are not « none ».
    [Fact]
    public async Task A_reading_while_the_first_company_is_declared_never_takes_the_file_for_lost()
    {
        for (var instance = 0; instance < 100; instance++)
        {
            var journal = new FilePartnerCompanyJournal(Path.Combine(folder, $"instance-{instance}"), skipped.Add);
            var readings = Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
            {
                while (!(await journal.ReadAsync(Token)).Any())
                {
                }
            }, Token)).ToList();

            await journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("Lumen Bank", "https://login.lumenbank.example"), Token);

            await Task.WhenAll(readings);
        }
    }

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

    private const string Rest = "\"by\":\"Nadia\",\"at\":\"2027-01-06T10:00:00Z\"";

    /// <summary>The one database of the test, its schema applied when it is first asked for.</summary>
    private string Database => database ??= SqliteSchema.AppliedIn(folder);

    private string JournalFile => Path.Combine(folder, ".catalogue", "partner-companies.jsonl");

    /// <summary>What may be damaged in a line, or come of a later version: each names Lumen Bank, none can be applied.</summary>
    public static TheoryData<string, string> LinesNothingCanApply() => Both(
        Withdrawal(7, "lumen-bank", "06/01/2027"),
        Withdrawal(1, "lumen-bank", "2027-02-10T10:00:00Z"),
        """{"kind":"withdrawal","company":"lumen-bank","by":"Nadia","at":"2027-02-10T10:00:00Z"}""",
        """{"id":"7","kind":"withdrawal","company":"lumen-bank","by":"Nadia","at":"2027-02-10T10:00:00Z"}""",
        """{"id":"00000000000000000000000000000007","kind":"withdrawal","company":"lumen-bank","by":{"name":"Nadia"},"at":"2027-02-10T10:00:00Z"}""",
        """{"id":"00000000000000000000000000000007","kind":"withdrawal","company":"lumen-bank","by":" ","at":"2027-02-10T10:00:00Z"}""",
        """{"id":"00000000000000000000000000000007","kind":"withdrawal","company":"lumen-bank","by":"Nadia"}""",
        """{"id":"00000000000000000000000000000007","kind":"suspension","company":"lumen-bank",""" + Rest + "}",
        ChangeLine(7, "lumen-bank", "no issuer"),
        ChangeLine(7, "lumen-bank", "https://new.example", "Lumen Bank"),
        ChangeLine(7, "lumen-bank", "https://new.example").Replace("marc.roy@lumenbank.example", "marc", StringComparison.Ordinal),
        ChangeLine(7, "lumen-bank", "https://new.example").Replace("A new name", "…", StringComparison.Ordinal),
        DeclarationLine(7, "lumen-bank", "Lumen Bank", "https://new.example"),
        DeclarationLine(7, "lumen-bank", " ", "https://new.example"));

    /// <summary>A declaration from a file whose address or openings cannot be read: nobody could tell what awaits an answer.</summary>
    public static TheoryData<string, string> ImportsNothingCanApply() => Both(
        [.. new[] { "\"address\":\"Lumen/Group\"", "\"address\":\"norda-bank\"", "\"proposed\":{}", "\"proposed\":[null]", "\"proposed\":[{}]", Proposed("", "\"payments-team\""), Proposed("acme", ""), Proposed("acme", "\"Payments Team\"") }
            .Select(import => DeclarationLine(7, "lumen-bank", "Lumen Bank", "https://login.lumenbank.example").TrimEnd('}') + "," + import + "}")]);

    private static string Proposed(string api, string teams) => $"\"proposed\":[{{\"api\":\"{api}\",\"teams\":[{teams}]}}]";

    public static TheoryData<string, string> LinesThatNameNoCompany() => Both(
        "{ not json", "null", "[]", "\"lumen-bank\"",
        """{"id":"00000000000000000000000000000007","kind":"withdrawal",""" + Rest + "}",
        """{"id":"00000000000000000000000000000007","kind":"withdrawal","company":5,""" + Rest + "}",
        Withdrawal(7, "Lumen Bank", "2027-02-10T10:00:00Z"));

    private static TheoryData<string, string> Both(params string[] lines)
    {
        var rows = new TheoryData<string, string>();
        foreach (var line in lines)
        {
            rows.Add("file", line);
            rows.Add("sqlite", line);
        }

        return rows;
    }

    private static string DeclarationLine(int id, string company, string name, string issuer) =>
        $"{{\"id\":\"{id:D32}\",\"company\":\"{company}\",{Rest},\"name\":\"{name}\",\"issuer\":\"{issuer}\",\"administrator\":\"marc.roy@lumenbank.example\"}}";

    private static string ChangeLine(int id, string company, string issuer, string address = "lumen-group") =>
        $"{{\"id\":\"{id:D32}\",\"kind\":\"change\",\"company\":\"{company}\",{Rest},\"name\":\"A new name\",\"address\":\"{address}\",\"issuer\":\"{issuer}\",\"administrator\":\"marc.roy@lumenbank.example\"}}";

    private static string Withdrawal(int id, string company, string at) =>
        $"{{\"id\":\"{id:D32}\",\"kind\":\"withdrawal\",\"company\":\"{company}\",\"by\":\"Nadia\",\"at\":\"{at}\"}}";

    /// <summary>Adds these lines to the journal, whole, as they are.</summary>
    private async Task KeepAsync(string mode, params string[] lines)
    {
        if (mode == "file")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(JournalFile)!);
            await File.AppendAllLinesAsync(JournalFile, lines, Token);
            return;
        }

        foreach (var line in lines)
        {
            SqliteSchema.Execute(Database, $"INSERT INTO partner_companies (id, line) VALUES ('{Guid.NewGuid():N}', '{line.Replace("'", "''", StringComparison.Ordinal)}')");
        }
    }

    private IPartnerCompanyJournalGateway JournalOf(string mode) => mode == "file"
        ? new FilePartnerCompanyJournal(folder, skipped.Add)
        : new DatabasePartnerCompanyJournal(new SqliteStateDatabase(Database), skipped.Add);

    private static PartnerDeclaration Declaration(string name, string issuer) => new(
        new FederatedCompany(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of("marc.roy@lumenbank.example"))),
        new PartnerDecisionTrace(new PartnerDecider("Nadia"), Declared));

    private static OrdinaryPartnerCompanyDecision Decided(PartnerCompanyChange change, int day) => new(change,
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
