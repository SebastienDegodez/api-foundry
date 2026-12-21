using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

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

    [Fact]
    public async Task A_line_it_cannot_read_is_skipped_and_told()
    {
        Directory.CreateDirectory(Path.Combine(folder, ".catalogue"));
        await File.WriteAllTextAsync(Path.Combine(folder, ".catalogue", "partner-companies.jsonl"), string.Join('\n',
            "{ not json",
            "null",
            """{"company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"1","company":"Lumen Bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"2","company":"lumen-bank","name":" ","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"3","company":"lumen-bank","name":"Lumen Bank","issuer":"a.example","administrator":"a@b.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"4","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a","by":"Nadia","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"5","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":" ","at":"2027-01-06T10:00:00Z"}""",
            """{"id":"6","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia","at":"06/01/2027"}""",
            """{"id":"7","company":"lumen-bank","name":"Lumen Bank","issuer":"https://a.example","administrator":"a@b.example","by":"Nadia"}""",
            """{"id":"8","company":"norda-bank","name":"Norda Bank","issuer":"https://id.nordabank.example","administrator":"marc.roy@lumenbank.example","by":"Nadia","at":"2027-01-06T10:00:00Z"}""") + "\n", Token);

        Assert.Equal([Declaration("Norda Bank", "https://id.nordabank.example")], await JournalOf("file").ReadAsync(Token));
        Assert.Equal(10, skipped.Count);
    }

    // The database keeps one row per company: a row that cannot be read still holds its slug, and nothing is kept beside it.
    [Fact]
    public async Task A_declaration_the_database_does_not_keep_is_an_error_never_a_success()
    {
        var database = SqliteSchema.AppliedIn(folder);
        SqliteSchema.Execute(database, "INSERT INTO partner_companies (id, company, issuer, line) VALUES ('1', 'lumen-bank', 'https://a.example', '{ torn')");
        var journal = new DatabasePartnerCompanyJournal(new SqliteStateDatabase(database), skipped.Add);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            journal.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("Lumen Bank", "https://login.lumenbank.example"), Token));

        Assert.Contains("lumen-bank", refused.Message, StringComparison.Ordinal);
        Assert.Empty(await journal.ReadAsync(Token));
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
        var known = new KnownPartnerCompanies([seeded], journal);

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

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
