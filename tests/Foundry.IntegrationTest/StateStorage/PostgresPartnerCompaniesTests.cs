using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Catalogue;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The partner companies an administrator declared (FR-603), in the PostgreSQL database every replica shares, its schema
/// applied from the chart's schema project: a declaration reads back on another replica as made, one identifier is kept once,
/// and of two replicas declaring one company or one issuer at once, one is refused.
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

        await first.RecordAsync(id, norda, Token);
        await second.RecordAsync(id, norda, Token);
        await second.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), lumen, Token);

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
    public async Task A_declaration_a_row_that_cannot_be_read_keeps_out_is_an_error_never_a_success()
    {
        await postgres.ExecuteAsync(database, "INSERT INTO partner_companies (id, company, issuer, line) VALUES ('1', 'lumen-bank', 'https://a.example', '{ torn')");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Replica().RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), Declaration("Lumen Bank", "https://login.lumenbank.example"), Token));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Task<Exception?> RefusalOf(IPartnerCompanyJournalGateway replica, PartnerDeclaration declaration) =>
        Task.Run(async () => await Record.ExceptionAsync(() => replica.RecordAsync(new PartnerDeclarationId(Guid.NewGuid()), declaration, Token)), Token);

    private IPartnerCompanyJournalGateway Replica()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:storage:mode"] = "postgresql",
            ["foundry:storage:postgresql:connection-path"] = secret,
        }).Build();
        var replica = new ServiceCollection().AddCatalogueModule(configuration).BuildServiceProvider();
        replicas.Add(replica);
        return replica.GetRequiredService<IPartnerCompanyJournalGateway>();
    }

    private static PartnerDeclaration Declaration(string name, string issuer) => new(
        new FederatedCompany(PartnerCompany.Named(name), new PartnerFederation(PartnerIssuer.Of(issuer), PartnerAdministrator.Of("marc.roy@lumenbank.example"))),
        new PartnerDecisionTrace(new PartnerDecider("Nadia"), new DateTimeOffset(2027, 1, 6, 10, 0, 0, TimeSpan.Zero)));
}
