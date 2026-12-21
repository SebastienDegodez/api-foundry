using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rules of the generation fixed by the lock of Kiota (EP-004-S04) the scenarios of locked-client-generation.feature do
/// not reach: how the names of --ops are read, which places of a lock name a version, what each value refuses, and the
/// lock read from a file that is not one Kiota wrote.
/// </summary>
public sealed class ClientLockRulesTests : IDisposable
{
    private static readonly ClientName AcmePayments = ClientName.Of(new ApiName("acme-payments"));

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public void Dispose() => repository.Delete(recursive: true);

    [Fact]
    public void The_operations_asked_are_read_once_each_in_the_order_typed_whether_listed_with_commas_or_option_after_option() =>
        Assert.Equal(["refunds.create", "refunds.get", "payments.list"],
            OperationSelection.Of([" refunds.create, refunds.get ,", "refunds.create", "payments.list"])!.Names);

    [Fact]
    public void No_operation_named_asks_for_the_whole_client()
    {
        Assert.Null(OperationSelection.Of([]));
        Assert.Null(OperationSelection.Of(["", " , "]));
    }

    [Theory]
    [InlineData("../AcmePayments-2.3.0.openapi.yaml", "2.3.0")]
    [InlineData("../AcmePayments-2.3.0-rc.1.openapi.yaml", "2.3.0-rc.1")]
    [InlineData("../AcmePayments-.openapi.yaml", null)]
    [InlineData("AcmePayments-2.3.0.openapi.yaml", null)]
    [InlineData("../AcmePayments-2.3.0.yaml", null)]
    [InlineData("../AcmeLedger-2.3.0.openapi.yaml", null)]
    [InlineData("../../../../tmp/foundry-client-x1/openapi.yaml", null)]
    public void Only_the_place_of_a_contract_Foundry_handed_to_Kiota_names_a_version(string location, string? version) =>
        Assert.Equal(version, ContractFile.VersionIn(AcmePayments, location)?.Value);

    [Theory]
    [InlineData("../2.3.0")]
    [InlineData("2.3.0\\..")]
    public void A_version_holding_a_separator_of_paths_names_no_file(string version) =>
        Assert.Throws<ArgumentException>(() => new ContractFile(AcmePayments, new ApiVersion(version)));

    [Fact]
    public void The_file_of_a_contract_is_named_by_its_client_and_version_beside_the_folders_of_the_clients() =>
        Assert.Equal("src/Generated/AcmePayments-2.3.0.openapi.yaml", new ContractFile(AcmePayments, new ApiVersion("2.3.0")).RepositoryPath);

    [Fact]
    public void Each_value_refuses_what_is_missing()
    {
        Assert.Throws<ArgumentNullException>(() => new ContractFile(null!, new ApiVersion("2.3.0")));
        Assert.Throws<ArgumentNullException>(() => new ContractFile(AcmePayments, null!));
        Assert.Throws<ArgumentNullException>(() => ContractFile.VersionIn(null!, "../AcmePayments-2.3.0.openapi.yaml"));
        Assert.Throws<ArgumentNullException>(() => ContractFile.VersionIn(AcmePayments, null!));
        Assert.Throws<ArgumentNullException>(() => new ClientLock("../AcmePayments-2.3.0.openapi.yaml", GenerationFilters.None).VersionOf(null!));
        Assert.Throws<ArgumentNullException>(() => new ClientOperations([]).FiltersOf(null!));
        Assert.Throws<ArgumentNullException>(() => new GenerationRequest(null, false).FiltersFrom(null!, null));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{ "includePatterns": [] }""")]
    public async Task A_lock_that_is_not_one_Kiota_wrote_names_no_contract_Foundry_served(string content)
    {
        WriteLock(content);

        var refused = await Assert.ThrowsAsync<ClientLockNotFromFoundryException>(() =>
            new KiotaLockFiles(repository.FullName).LockOfAsync(AcmePayments, TestContext.Current.CancellationToken));

        Assert.Equal("src/Generated/AcmePayments/kiota-lock.json", refused.Lock);
    }

    [Fact]
    public async Task A_lock_without_filters_keeps_the_whole_client()
    {
        WriteLock("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml" }""");

        var read = await new KiotaLockFiles(repository.FullName).LockOfAsync(AcmePayments, TestContext.Current.CancellationToken);

        Assert.Equal(("../AcmePayments-2.3.0.openapi.yaml", 0, 0), (read!.ContractLocation, read.Filters.Included.Count, read.Filters.Excluded.Count));
    }

    private void WriteLock(string content)
    {
        var folder = Directory.CreateDirectory(Path.Combine(repository.FullName, "src", "Generated", "AcmePayments"));
        File.WriteAllText(Path.Combine(folder.FullName, "kiota-lock.json"), content);
    }
}
