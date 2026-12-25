using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rules of the generation fixed by the lock of Kiota (EP-004-S04) the scenarios of locked-client-generation.feature do
/// not reach: how the names of --ops are read, which places of a lock name a version, what each value refuses, the lock read
/// from a file that is not one Kiota wrote or whose patterns would be read by Kiota as options, and the version of Kiota
/// that wrote it.
/// </summary>
public sealed class ClientLockRulesTests : IDisposable
{
    private static readonly ClientName AcmePayments = ClientName.Of(new ApiName("acme-payments"));

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public void Dispose() => repository.Delete(recursive: true);

    [Fact]
    public void The_operations_asked_are_read_once_each_in_the_order_typed_whether_listed_with_commas_or_option_after_option() =>
        Assert.Equal(["refunds.create", "refunds.get", "payments.list"],
            OperationSelection.Of([" refunds.create, refunds.get ,", "refunds.create", "payments.list"])!.Names.Select(name => name.Value));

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
    [InlineData("../AcmePayments-../../../etc/x.openapi.yaml", null)]
    [InlineData("../AcmePayments-2.3.0\\..\\x.openapi.yaml", null)]
    public void Only_the_place_of_a_contract_Foundry_handed_to_Kiota_names_a_version(string location, string? version) =>
        Assert.Equal(version, ContractFile.VersionIn(AcmePayments, new ContractPlace(location))?.Value);

    // The name of the API itself, so that « Acme Payments » and « acme-payments », one package, are two contracts.
    [Theory]
    [InlineData("acme-payments", "src/generated/acme-payments-2.3.0.openapi.yaml")]
    [InlineData("Acme Payments", "src/generated/Acme%20Payments-2.3.0.openapi.yaml")]
    [InlineData("acme/payments", "src/generated/acme%2Fpayments-2.3.0.openapi.yaml")]
    public void The_file_of_the_contract_of_a_Python_client_is_named_by_its_API_and_read_back(string api, string file)
    {
        var client = ClientName.Of(new ApiName(api), ClientLanguage.Python);
        var contract = new ContractFile(client, new ApiVersion("2.3.0"));

        Assert.Equal((file, "src/generated/acme_payments"), (contract.RepositoryPath, client.Folder));
        Assert.Equal("2.3.0", ContractFile.VersionIn(client, new ContractPlace("../" + contract.Name))?.Value);
    }

    [Theory]
    [InlineData("../acme-payments-2.3.0.openapi.yaml", false)]
    [InlineData("../acme-payments-2.3.0-rc.1.openapi.yaml", false)]
    [InlineData("../acme-payments-.openapi.yaml", false)]
    [InlineData("../Acme%20Payments-2.3.0.openapi.yaml", true)]
    [InlineData("../Acme%20Payments-2.3.0-rc.1.openapi.yaml", true)]
    [InlineData("../Acme%20Payments.openapi.yaml", false)]
    [InlineData("../Acme Payments-2.3.0.openapi.yaml", false)]
    [InlineData("../acme-payments--2.3.0.openapi.yaml", true)]
    [InlineData("../acme-payments.openapi.yaml", false)]
    [InlineData("../AcmePayments-2.3.0.openapi.yaml", false)]
    [InlineData("../acme-ledger-2.3.0.openapi.yaml", false)]
    [InlineData("../--2.3.0.openapi.yaml", false)]
    [InlineData("../.openapi.yaml", false)]
    [InlineData("../tmp/openapi.openapi.yaml", false)]
    [InlineData("../../../../tmp/foundry-client-x1/openapi.yaml", false)]
    [InlineData("Acme%20Payments-2.3.0.openapi.yaml", false)]
    public void Only_a_contract_Foundry_handed_to_Kiota_for_another_API_is_of_another(string location, bool another) =>
        Assert.Equal(another, ContractFile.IsOfAnother(ClientName.Of(new ApiName("acme-payments"), ClientLanguage.Python), new ContractPlace(location)));

    // In Java, the package keeps nothing between the words: more names give the same one.
    [Theory]
    [InlineData("../acme-payments-2.3.0.openapi.yaml", false)]
    [InlineData("../acmepayments-2.3.0.openapi.yaml", true)]
    [InlineData("../acme_payments-2.3.0-rc.1.openapi.yaml", true)]
    [InlineData("../Acme%20Payments-2.3.0.openapi.yaml", true)]
    [InlineData("../acme-payments.openapi.yaml", false)]
    [InlineData("../acme-ledger-2.3.0.openapi.yaml", false)]
    public void Only_a_contract_of_another_API_of_the_same_Java_package_is_of_another(string location, bool another) =>
        Assert.Equal(another, ContractFile.IsOfAnother(ClientName.Of(new ApiName("acme-payments"), ClientLanguage.Java), new ContractPlace(location)));

    // The other way round: the client of « acme-payments- » is told from that of acme-payments, and its own lock is its own.
    [Theory]
    [InlineData("../acme-payments--2.3.0.openapi.yaml", true)]
    [InlineData("../acme-payments-2.3.0.openapi.yaml", false)]
    public void Two_names_a_final_hyphen_tells_apart_are_two_APIs(string location, bool held)
    {
        var client = ClientName.Of(new ApiName("acme-payments-"), ClientLanguage.Python);
        var locked = new ClientLock(new LockedOrigin(new ContractPlace(location), null), new LockedCode(LockedLanguage.Of(ClientLanguage.Python), GenerationFilters.None));

        Assert.Equal(held, locked.IsHeldBy(client));
        Assert.Equal(held, Record.Exception(() => locked.RequireHeldBy(client)) is null);
    }

    // A lock written by hand names the contract as its author did: the same API all the same.
    [Theory]
    [InlineData("../acme-payments.openapi.yaml")]
    [InlineData("../acme-payments-2.3.0.openapi.yaml")]
    [InlineData("../Acme%20Payments-2.3.0.openapi.yaml")]
    public void No_lock_of_a_dotnet_client_is_of_another_API(string location) =>
        Assert.False(ContractFile.IsOfAnother(AcmePayments, new ContractPlace(location)));

    [Theory]
    [InlineData("../2.3.0")]
    [InlineData("2.3.0\\..")]
    public void A_version_holding_a_separator_of_paths_names_no_file(string version) =>
        Assert.Equal(version, Assert.Throws<ContractVersionUnnamableException>(() => new ContractFile(AcmePayments, new ApiVersion(version))).Version.Value);

    [Fact]
    public void The_file_of_a_contract_is_named_by_its_client_and_version_beside_the_folders_of_the_clients() =>
        Assert.Equal("src/Generated/AcmePayments-2.3.0.openapi.yaml", new ContractFile(AcmePayments, new ApiVersion("2.3.0")).RepositoryPath);

    [Fact]
    public void Each_value_refuses_what_is_missing()
    {
        Assert.Throws<ArgumentNullException>(() => new ContractFile(null!, new ApiVersion("2.3.0")));
        Assert.Throws<ArgumentNullException>(() => new ContractFile(AcmePayments, null!));
        Assert.Throws<ArgumentNullException>(() => ContractFile.VersionIn(null!, new ContractPlace("../AcmePayments-2.3.0.openapi.yaml")));
        Assert.Throws<ArgumentNullException>(() => ContractFile.VersionIn(AcmePayments, null!));
        Assert.Throws<ArgumentNullException>(() => ContractFile.IsOfAnother(null!, new ContractPlace("../AcmePayments-2.3.0.openapi.yaml")));
        Assert.Throws<ArgumentNullException>(() => ContractFile.IsOfAnother(AcmePayments, null!));
        Assert.Throws<ArgumentNullException>(() => Locked(null).RequireHeldBy(null!));
        Assert.Throws<ArgumentNullException>(() => Locked(null).IsHeldBy(null!));
        Assert.Throws<ArgumentNullException>(() => LockedLanguage.DotNet.Is(null!));
        Assert.Throws<ArgumentNullException>(() => ClientName.Of(null!, ClientLanguage.Python));
        Assert.Throws<ArgumentNullException>(() => ClientName.Of(new ApiName("acme-payments"), null!));
        Assert.Throws<ArgumentNullException>(() => new ContractPlace(null!));
        Assert.Throws<ArgumentNullException>(() => new OperationFilter(null!));
        Assert.Throws<ArgumentNullException>(() => Locked(null).VersionOf(null!));
        Assert.Throws<ArgumentNullException>(() => Locked(null).WrittenByOtherThan(null!));
        Assert.Throws<ArgumentNullException>(() => new ClientOperations([]).FiltersOf(null!));
        Assert.Throws<ArgumentNullException>(() => new GenerationRequest(null, false).FiltersFrom(null!, null));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("-o")]
    [InlineData("--output=/home/karim/.ssh")]
    [InlineData("@/tmp/options.rsp")]
    public void A_filter_of_Kiota_is_a_pattern_of_paths_never_an_option_nor_a_response_file(string pattern) =>
        Assert.Throws<ArgumentException>(() => new OperationFilter(pattern));

    [Fact]
    public void A_filter_of_Kiota_keeps_its_pattern() =>
        Assert.Equal("/payments/**", new OperationFilter("/payments/**").Pattern);

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{ "includePatterns": [] }""")]
    [InlineData("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml", "language": 42 }""")]
    [InlineData("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml", "includePatterns": [""] }""")]
    [InlineData("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml", "includePatterns": [null] }""")]
    [InlineData("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml", "includePatterns": [42] }""")]
    [InlineData("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml", "includePatterns": ["--output=/home/karim"] }""")]
    [InlineData("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml", "excludePatterns": ["-o"] }""")]
    [InlineData("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml", "excludePatterns": ["@/tmp/options.rsp"] }""")]
    public async Task A_lock_that_is_not_one_Kiota_wrote_is_unreadable(string content)
    {
        WriteLock(content);

        var refused = await Assert.ThrowsAsync<ClientLockUnreadableException>(() =>
            new KiotaLockFiles(repository.FullName).LockOfAsync(AcmePayments, TestContext.Current.CancellationToken));

        Assert.Equal("src/Generated/AcmePayments/kiota-lock.json", refused.Lock);
    }

    // A pattern as Kiota reads it, an operation without operationId included; a contract whose operations are unknown refuses nothing.
    [Theory]
    [InlineData("/payments/**", true)]
    [InlineData("/payments/*/refunds", true)]
    [InlineData("/payments/{id}/refunds#POST", true)]
    [InlineData("/payments/foo/refunds#POST", false)]
    [InlineData("/health#GET", true)]
    [InlineData("/health#", true)]
    [InlineData("/[hx]ealth", true)]
    [InlineData("/health#POST", false)]
    public void The_filters_of_a_lock_are_kept_while_each_names_an_operation_of_the_contract(string pattern, bool kept)
    {
        var operations = new ClientOperations(
        [
            new ClientOperation(new ClientOperationId("refunds.create"), new OperationAddress("/payments/{paymentId}/refunds", "POST")),
            new ClientOperation(null, new OperationAddress("/health", "GET")),
        ]);
        var locked = Locked(null) with { Code = new LockedCode(LockedLanguage.DotNet, new GenerationFilters(new OperationFilters([new OperationFilter("/payments/{paymentId}/refunds#POST"), new OperationFilter(pattern)]), OperationFilters.None)) };
        var request = new GenerationRequest(null, true);

        var refused = Record.Exception(() => Assert.Same(locked.Filters, request.FiltersFrom(operations, locked)));

        Assert.Equal(kept ? null : [pattern], (refused as LockedOperationsNotInContractException)?.Filters);
        Assert.Same(locked.Filters, request.FiltersFrom(new ClientOperations([]), locked));
    }

    [Fact]
    public async Task A_lock_without_filters_keeps_the_whole_client()
    {
        WriteLock("""{ "descriptionLocation": "../AcmePayments-2.3.0.openapi.yaml" }""");

        var read = await new KiotaLockFiles(repository.FullName).LockOfAsync(AcmePayments, TestContext.Current.CancellationToken);

        Assert.Equal(("../AcmePayments-2.3.0.openapi.yaml", 0, 0), (read!.Origin.Contract.Value, read.Filters.Included.Patterns().Count, read.Filters.Excluded.Patterns().Count));
    }

    [Theory]
    [InlineData(", \"kiotaVersion\": \"1.39.0+0123abc\"", "1.39.0")]
    [InlineData(", \"kiotaVersion\": \" \"", null)]
    [InlineData(", \"kiotaVersion\": null", null)]
    [InlineData("", null)]
    public async Task The_lock_names_the_version_of_Kiota_that_wrote_it_when_it_says(string written, string? version)
    {
        WriteLock("{ \"descriptionLocation\": \"../AcmePayments-2.3.0.openapi.yaml\"" + written + " }");

        var read = await new KiotaLockFiles(repository.FullName).LockOfAsync(AcmePayments, TestContext.Current.CancellationToken);

        Assert.Equal(version, read!.Origin.Generator?.Value);
    }

    // A lock that does not say its language is read as .NET, the one Foundry generates.
    [Theory]
    [InlineData(", \"language\": \"CSharp\"", "CSharp", true)]
    [InlineData(", \"language\": \" csharp \"", "csharp", true)]
    [InlineData(", \"language\": \"Python\"", "Python", false)]
    [InlineData(", \"language\": \" \"", "CSharp", true)]
    [InlineData(", \"language\": null", "CSharp", true)]
    [InlineData("", "CSharp", true)]
    public async Task The_lock_names_the_language_of_the_client_when_it_says(string written, string language, bool dotNet)
    {
        WriteLock("{ \"descriptionLocation\": \"../AcmePayments-2.3.0.openapi.yaml\"" + written + " }");

        var read = await new KiotaLockFiles(repository.FullName).LockOfAsync(AcmePayments, TestContext.Current.CancellationToken);

        Assert.Equal((language, dotNet), (read!.Code.Language.Value, read.Code.Language.IsDotNet()));
    }

    [Fact]
    public async Task A_lock_that_does_not_say_its_language_is_of_the_one_of_its_folder()
    {
        WriteLock("""{ "descriptionLocation": "../acme-payments-2.3.0.openapi.yaml" }""", "generated/acme_payments");
        var client = ClientName.Of(new ApiName("acme-payments"), ClientLanguage.Python);

        var read = await new KiotaLockFiles(repository.FullName).LockOfAsync(client, TestContext.Current.CancellationToken);

        Assert.True(read!.Code.Language.Is(ClientLanguage.Python));
        read.RequireHeldBy(client);
    }

    [Theory]
    [InlineData("1.39.0", "1.39.0")]
    [InlineData("1.40.0", null)]
    [InlineData(null, null)]
    public void A_lock_written_by_another_Kiota_than_the_pinned_one_names_it(string? written, string? warned) =>
        Assert.Equal(warned, Locked(written).WrittenByOtherThan(new PinnedGenerator(GeneratorVersion.Of("1.40.0")))?.Value);

    private static ClientLock Locked(string? generator) =>
        new(new LockedOrigin(new ContractPlace("../AcmePayments-2.3.0.openapi.yaml"), generator is null ? null : GeneratorVersion.Of(generator)), new LockedCode(LockedLanguage.DotNet, GenerationFilters.None));

    private void WriteLock(string content, string client = "Generated/AcmePayments")
    {
        var folder = Directory.CreateDirectory(Path.Combine(repository.FullName, "src", client));
        File.WriteAllText(Path.Combine(folder.FullName, "kiota-lock.json"), content);
    }
}
