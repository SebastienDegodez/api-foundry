using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.StateStorage;

/// <summary>
/// The mocks of the partner companies and the sandbox repository (FR-604) in the PostgreSQL database every replica shares, its
/// schema applied from the chart's schema project: what one replica writes, the other reads.
/// </summary>
public sealed class PostgresPartnerMocksTests(PostgresServer postgres) : IClassFixture<PostgresServer>
{
    private static readonly PartnerCompanyId Lumen = new("lumen-bank");
    private static readonly DateTimeOffset At = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task What_a_replica_writes_the_other_reads_and_the_last_declaration_is_in_force()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var secret = postgres.SecretOf(await postgres.AppliedDatabaseAsync());
        await using var first = Started(secret);
        await using var second = Started(secret);
        var mocks = new PartnerMocks([new PartnerMock(new ApiName("acme-payments"), PartnerMockName.Of(new ApiName("acme-payments"), Lumen),
            new PartnerMockFiles(new ApiVersion("2.3.0"), "{\"é\":1}\n", "operations: {}\n", new PartnerMockCounts(14, 12)), new PartnerMockDates(At, At))]);
        Assert.Null(await second.GetRequiredService<IKeptPartnerMocksGateway>().MocksOfAsync(Lumen, cancellation));

        await first.GetRequiredService<IPartnerMockStoreGateway>().WriteAsync(Lumen, new PartnerMocks([]), cancellation);
        await first.GetRequiredService<IPartnerMockStoreGateway>().WriteAsync(Lumen, mocks, cancellation);
        await DeclareAsync(first, "acme-org/former", cancellation);
        await DeclareAsync(second, "acme-org/sandbox", cancellation);

        Assert.Equal(mocks, await second.GetRequiredService<IKeptPartnerMocksGateway>().MocksOfAsync(Lumen, cancellation));
        Assert.Equal("acme-org/sandbox", (await first.GetRequiredService<IKeptSandboxRepositoryGateway>().CurrentAsync(cancellation))!.Name.Value);
    }

    private static Task DeclareAsync(ServiceProvider replica, string name, CancellationToken cancellation) => replica.GetRequiredService<ISandboxRepositoryJournalGateway>().RecordAsync(
        new SandboxDeclarationId(Guid.NewGuid()), new SandboxRepository(new RepositoryName(Forge.GitHub, name), new PartnerDecisionTrace(new PartnerDecider("Thomas"), At)), cancellation);

    private static ServiceProvider Started(string secret) => new ServiceCollection().AddCatalogueModule(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["foundry:storage:mode"] = "postgresql",
        ["foundry:storage:postgresql:connection-path"] = secret,
    }).Build()).BuildServiceProvider();
}
