using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The decisions about the partner companies (FR-603), in the PostgreSQL database every replica shares, its schema
/// applied from the chart's schema project: a declaration reads back on another replica as made, one identifier is kept once,
/// of two replicas declaring one company or one issuer at once, one is refused, and so is one of two that change or withdraw the
/// same company at once, that import it at once, or that answer otherwise for one opening at once.
/// </summary>
public sealed class PostgresPartnerCompaniesTests(PostgresServer postgres) : IClassFixture<PostgresServer>, IAsyncLifetime
{
    /// <summary>The rounds of a race between two replicas: enough that their insertions overlap.</summary>
    private const int Rounds = 20;

    private readonly List<ServiceProvider> replicas = [];
    private string database = "";
    private string secret = "";

    public async ValueTask InitializeAsync()
    {
        database = await postgres.AppliedDatabaseAsync();
        secret = postgres.SecretOf(database);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var replica in replicas)
        {
            await replica.DisposeAsync();
        }

        await postgres.ExecuteAsync("foundry", "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE datname = '" + database + "'");
    }

    [Fact]
    public async Task A_declaration_of_one_replica_reads_back_on_the_other_and_its_identifier_is_kept_once()
    {
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");
        var norda = Declaration("Norda Bank", "https://id.nordabank.example");
        var id = new PartnerDeclarationId(Guid.NewGuid());
        var (first, second) = (Replica(), Replica());
        Assert.Empty(await second.ReadAsync(Token));

        await first.RecordAsync(Decision(id, PartnerCompanyChange.Declaring(norda.Declared)), Token);
        await second.RecordAsync(Decision(id, PartnerCompanyChange.Declaring(norda.Declared)), Token);
        await second.RecordAsync(Decision(new PartnerDeclarationId(Guid.NewGuid()), PartnerCompanyChange.Declaring(lumen.Declared)), Token);

        Assert.Equal([lumen, norda], await first.ReadAsync(Token));
        Assert.Equal("2", await postgres.ExecuteAsync(database, "SELECT count(*) FROM partner_companies"));
    }

    [Fact]
    public async Task Two_replicas_declaring_one_company_or_one_issuer_at_once_keep_one()
    {
        var (first, second) = (Replica(), Replica());
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var sameCompany = await Task.WhenAll(
                RefusalOf(first, Declaration($"Company {round}", $"https://a{round}.example")),
                RefusalOf(second, Declaration($"Company {round}", $"https://b{round}.example")));
            var sameIssuer = await Task.WhenAll(
                RefusalOf(first, Declaration($"First {round}", $"https://c{round}.example")),
                RefusalOf(second, Declaration($"Second {round}", $"https://c{round}.example/")));

            Assert.IsType<PartnerCompanyAlreadyDeclaredException>(Assert.Single(sameCompany, refusal => refusal is not null));
            Assert.IsType<PartnerIssuerTakenException>(Assert.Single(sameIssuer, refusal => refusal is not null));
            Assert.Equal(2 * round, (await first.ReadAsync(Token)).Count());
        }
    }

    [Fact]
    public async Task Of_a_change_and_a_withdrawal_made_at_once_on_two_replicas_one_is_refused_and_the_journal_keeps_the_other()
    {
        var (first, second) = (Replica(), Replica());
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var lumen = Declaration($"Lumen {round}", $"https://lumen{round}.example").Declared;
            Assert.Null(await RefusalOf(first, new PartnerDeclaration(lumen, Trace)));
            lumen = (await first.ReadAsync(Token)).WithSlugOf(lumen.Id.Value)!.Declared;
            var moved = lumen.Become(lumen.Portal.MovedTo(PortalAddress.Of($"moved-{round}")), lumen.Federation);

            var refusals = await Task.WhenAll(
                RefusalOf(first, PartnerCompanyChange.Changing(lumen, moved)), RefusalOf(second, PartnerCompanyChange.Withdrawing(lumen)));

            Assert.IsType<PartnerCompanyChangedException>(Assert.Single(refusals, refusal => refusal is not null));
            Assert.Equal(2 * round, (await second.ReadAsync(Token)).Journal.Count());
        }
    }

    [Fact]
    public async Task A_company_withdrawn_by_one_replica_and_declared_by_the_other_is_another_company()
    {
        var (first, second) = (Replica(), Replica());
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");
        Assert.Null(await RefusalOf(first, lumen));
        Assert.Null(await RefusalOf(second, PartnerCompanyChange.Withdrawing(lumen.Declared)));
        Assert.Empty(await first.ReadAsync(Token));

        Assert.Null(await RefusalOf(first, lumen));

        var again = Assert.Single(await second.ReadAsync(Token)).Declared;
        Assert.Equal((true, false), (again.Id.Value == lumen.Declared.Id.Value, again.Id == lumen.Declared.Id));
        Assert.Equal("3", await postgres.ExecuteAsync(database, "SELECT count(*) FROM partner_companies"));
    }

    // What a row that cannot be applied was, a withdrawal perhaps, nobody can tell: its company is closed until it is declared
    // again, on every replica alike; a row that names none fails the reading.
    [Fact]
    public async Task A_row_that_cannot_be_applied_closes_its_company_until_it_is_declared_again()
    {
        var lumen = Declaration("Lumen Bank", "https://login.lumenbank.example");
        Assert.Null(await RefusalOf(Replica(), lumen));
        await postgres.ExecuteAsync(database, "INSERT INTO partner_companies (id, line) VALUES ('1', '{\"kind\":\"suspension\",\"company\":\"lumen-bank\"}')");
        Assert.Empty(await Replica().ReadAsync(Token));

        Assert.Null(await RefusalOf(Replica(), lumen));
        var (first, second) = (Assert.Single(await Replica().ReadAsync(Token)), Assert.Single(await Replica().ReadAsync(Token)));
        await postgres.ExecuteAsync(database, "INSERT INTO partner_companies (id, line) VALUES ('2', '{ torn')");

        Assert.Equal(first, second);
        Assert.NotNull(first.Declared.Id.After);
        await Assert.ThrowsAsync<PartnerCompaniesUnavailableException>(() => Replica().ReadAsync(Token));
    }

    [Fact]
    public async Task Of_two_replicas_importing_one_company_at_once_one_is_refused_and_both_read_what_the_other_proposed()
    {
        var (first, second) = (Replica(), Replica());
        var proposed = ProposedOpenings.Of([new ProposedOpening(new ApiName("acme-payments"), ApiOwner.Of([new TeamSpaceId("payments-team")]))]);
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var lumen = PartnerCompanyChange.Declaring(new FederatedCompany(
                PartnerCompany.At(new PartnerCompanyId($"lumen-{round}"), $"Lumen {round}", PortalAddress.Of($"moved-{round}")),
                new PartnerFederation(PartnerIssuer.Of($"https://lumen{round}.example"), PartnerAdministrator.Of("marc.roy@lumenbank.example"))));

            var refusals = await Task.WhenAll(RefusalOf(first, Import(lumen, proposed)), RefusalOf(second, Import(lumen, proposed)));

            Assert.IsType<PartnerCompanyAlreadyDeclaredException>(Assert.Single(refusals, refusal => refusal is not null));
            foreach (var replica in (IPartnerCompanyJournalGateway[])[first, second])
            {
                var companies = await replica.ReadAsync(Token);
                var opening = Assert.Single(companies.Journal.ProposedTo(lumen.Id));
                Assert.Equal((new ApiName("acme-payments"), new TeamSpaceId("payments-team")), (opening.Api, Assert.Single(opening.Owner.Teams)));
                Assert.Equal($"moved-{round}", companies.WithSlugOf($"lumen-{round}")!.Declared.Company.Portal.Addresses.Current.Value);
            }
        }
    }

    // The answer and the direct decision hold the same journal: whichever comes second is decided on the first.
    [Fact]
    public async Task Of_two_replicas_answering_one_opening_otherwise_at_once_one_is_refused()
    {
        var (first, second) = (Openings(), Openings());
        foreach (var round in Enumerable.Range(1, Rounds))
        {
            var api = new ApiName($"acme-{round}");

            Task<Exception?> RefusalOf(IPartnerDecisionJournalGateway replica, PartnerDecisionKind kind) => Task.Run(async () => await Record.ExceptionAsync(() => replica.RecordAsync(
                new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(new PartnerMove(new PartnerOpening(api, new PartnerCompanyId("lumen-bank")), kind), Trace),
                decided => decided.About(api).Count == 0 ? true : throw new PartnerOpeningNotAwaitedException(api, "Lumen Bank"), Token)), Token);

            var refusals = await Task.WhenAll(RefusalOf(first, PartnerDecisionKind.Opening), RefusalOf(second, PartnerDecisionKind.Dismissal));

            Assert.IsType<PartnerOpeningNotAwaitedException>(Assert.Single(refusals, refusal => refusal is not null));
            Assert.Single((await second.ReadAsync(Token)).About(api));
        }
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Task<Exception?> RefusalOf(IPartnerCompanyJournalGateway replica, PartnerDeclaration declaration) =>
        RefusalOf(replica, PartnerCompanyChange.Declaring(declaration.Declared));

    private static Task<Exception?> RefusalOf(IPartnerCompanyJournalGateway replica, PartnerCompanyChange change) =>
        RefusalOf(replica, Decision(new PartnerDeclarationId(Guid.NewGuid()), change));

    private static Task<Exception?> RefusalOf(IPartnerCompanyJournalGateway replica, PartnerCompanyDecision decision) =>
        Task.Run(async () => await Record.ExceptionAsync(() => replica.RecordAsync(decision, Token)), Token);

    private static PartnerCompanyImport Import(PartnerCompanyChange declared, ProposedOpenings proposed) =>
        new(declared, new PartnerSignature(new PartnerDeclarationId(Guid.NewGuid()), Trace), proposed);

    private static PartnerDecisionTrace Trace => new(new PartnerDecider("Nadia"), new DateTimeOffset(2027, 1, 6, 10, 0, 0, TimeSpan.Zero));

    private static PartnerCompanyDecision Decision(PartnerDeclarationId id, PartnerCompanyChange change) => new OrdinaryPartnerCompanyDecision(change, new PartnerSignature(id, Trace));

    private IPartnerCompanyJournalGateway Replica() => Started().GetRequiredService<IPartnerCompanyJournalGateway>();

    private IPartnerDecisionJournalGateway Openings() => Started().GetRequiredService<IPartnerDecisionJournalGateway>();

    private ServiceProvider Started()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        var replica = new ServiceCollection().AddCatalogueModule(configuration).BuildServiceProvider();
        replicas.Add(replica);
        return replica;
    }

    private static PartnerDeclaration Declaration(string name, string issuer) => new(
        new FederatedCompany(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of("marc.roy@lumenbank.example"))),
        Trace);
}
