using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.UnitTest.StateStorage;

/// <summary>
/// What Foundry read last in Microcks, kept by each adapter an instance may choose and read back by a new start, so that the traffic
/// is counted while Microcks does not answer. Linked into Foundry.IntegrationTest, where it plays against PostgreSQL too.
/// </summary>
public abstract class MicrocksLastReadingStoresContractTests : IDisposable
{
    /// <summary>The statement that cuts every document kept in the middle.</summary>
    protected const string TornDocuments = "UPDATE microcks_last_reading SET document = '{ torn'";

    private static readonly ImportedApi Payments = new(
        ApiIdentity.Of("acme-payments", "2.3.0"), [new(Forge.GitHub, "acme/payments-contracts"), new(Forge.AzureDevOps, "Contoso/payments/acme-sdk")],
        ["domain=payments", "foundry-service-name=refunds-svc"], [new(Forge.GitHub, "acme/former-contracts")])
    {
        ImportedAt = new DateTimeOffset(2026, 12, 3, 14, 2, 0, TimeSpan.Zero),
    };

    private static readonly ImportedApi Events = ImportedApi.Of(ApiIdentity.Of("acme-events", "1.0.0")) with { Protocol = ImportedApiProtocol.Events };

    private readonly List<ServiceProvider> starts = [];

    protected string Folder { get; } = Directory.CreateTempSubdirectory("foundry-microcks-last-reading-").FullName;

    protected string DecisionsDirectory => Path.Combine(Folder, "decisions");

    /// <summary>The settings of a start in this suite's mode.</summary>
    protected abstract Dictionary<string, string?> Settings();

    /// <summary>Cuts every document kept in the middle, as a later version or a crash leaves one.</summary>
    protected abstract Task TearTheDocumentsAsync();

    [Fact]
    public async Task Nothing_was_read_before_the_first_reading()
    {
        Assert.Empty(await Start().ApisAsync(Stop));
        Assert.Null(await Start().ContractOfAsync(Payments.Api, Stop));
    }

    [Fact]
    public async Task The_APIs_and_their_contracts_are_read_back_by_a_new_start()
    {
        var contract = new ContractDocument("acme-payments.yaml", "openapi: 3.0.3 # « é »\n");
        await Start().KeepApisAsync([Payments, Events], Stop);
        await Start().KeepContractAsync(Payments.Api, contract, Stop);

        var read = await Start().ApisAsync(Stop);

        Assert.Equal([Payments.Api, Events.Api], read.Select(api => api.Api));
        Assert.Equal(Payments.Repositories, read[0].Repositories);
        Assert.Equal(Payments.UnlinkedRepositories, read[0].UnlinkedRepositories);
        Assert.Equal(Payments.Labels, read[0].Labels);
        Assert.Equal((Payments.ImportedAt, null), (read[0].ImportedAt, read[1].ImportedAt));
        Assert.Equal((ImportedApiProtocol.Rest, ImportedApiProtocol.Events), (read[0].Protocol, read[1].Protocol));
        Assert.Equal(contract, await Start().ContractOfAsync(Payments.Api, Stop));
    }

    [Fact]
    public async Task A_later_reading_takes_the_place_of_the_former_and_the_contract_of_an_API_that_is_gone_goes()
    {
        var next = ImportedApi.Of(ApiIdentity.Of("acme-payments", "2.4.0"));
        await Start().KeepApisAsync([Payments, next], Stop);
        await Start().KeepContractAsync(Payments.Api, new ContractDocument("former.yaml", "2.3.0"), Stop);
        await Start().KeepContractAsync(next.Api, new ContractDocument("next.yaml", "2.4.0"), Stop);
        await Start().KeepContractAsync(next.Api, new ContractDocument("next.yaml", "2.4.0, corrected"), Stop);

        await Start().KeepApisAsync([next], Stop);

        Assert.Equal([next.Api], (await Start().ApisAsync(Stop)).Select(api => api.Api));
        Assert.Null(await Start().ContractOfAsync(Payments.Api, Stop));
        Assert.Equal("2.4.0, corrected", (await Start().ContractOfAsync(next.Api, Stop))?.Content);
    }

    [Fact]
    public async Task A_document_nobody_can_read_counts_as_never_read_until_it_is_written_again()
    {
        await Start().KeepApisAsync([Payments], Stop);
        await Start().KeepContractAsync(Payments.Api, new ContractDocument("acme-payments.yaml", "2.3.0"), Stop);
        await TearTheDocumentsAsync();

        Assert.Empty(await Start().ApisAsync(Stop));
        Assert.Null(await Start().ContractOfAsync(Payments.Api, Stop));

        await Start().KeepApisAsync([Payments], Stop);
        Assert.Equal([Payments.Api], (await Start().ApisAsync(Stop)).Select(api => api.Api));
    }

    public void Dispose()
    {
        starts.ForEach(start => start.Dispose());
        SqliteConnection.ClearAllPools();
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private protected IMicrocksLastReadingGateway Start()
    {
        starts.Add(new ServiceCollection().AddStoresModule(new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build()).BuildServiceProvider());
        return starts[^1].GetRequiredService<IMicrocksLastReadingGateway>();
    }
}
