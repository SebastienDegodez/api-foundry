namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The refusals of <c>foundry client generate</c> made from the lock of the repository (EP-004-S04): what each says to do, in
/// words a person can follow or copy, and nothing written.
/// </summary>
public sealed class ClientGenerateCommandLineTests : IDisposable
{
    private const string Refunds = "/payments/{paymentId}/refunds#POST";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public void Dispose() => repository.Delete(recursive: true);

    [Fact]
    public async Task The_command_proposed_for_a_version_no_longer_served_is_one_a_shell_reads_as_written()
    {
        using var portal = new LocalAnswers(404, """{"reason":"ContractVersionNotServed","detail":"no"}""");

        await RefusedAsync(portal.Address, "Order API", Lock("OrderAPI", Refunds),
            "Order API 2.3.0, the version the lock of Kiota fixes, is no longer served by the catalogue: nothing was written. "
            + "To generate from the contract in force: foundry client generate 'Order API' --lang csharp --update\n");
    }

    [Theory]
    [InlineData("python")]
    [InlineData("java")]
    public async Task The_command_proposed_for_a_version_no_longer_served_is_in_the_language_of_the_client(string language)
    {
        using var portal = new LocalAnswers(404, """{"reason":"ContractVersionNotServed","detail":"no"}""");

        await RefusedAsync(portal.Address, "acme-payments", PackageLock(language, "acme-payments"),
            "acme-payments 2.3.0, the version the lock of Kiota fixes, is no longer served by the catalogue: nothing was written. "
            + "To generate from the contract in force: foundry client generate acme-payments --lang " + language + " --update\n");
    }

    [Theory]
    [InlineData("python", "src/generated/acme_payments")]
    [InlineData("java", "src/main/java/generated/acmepayments")]
    public Task The_client_of_another_API_whose_name_gives_the_same_package_is_not_replaced(string language, string folder) =>
        RefusedAsync("http://127.0.0.1:9", "acme-payments", PackageLock(language, "Acme%20Payments"),
            folder + "/ holds the client of another API, whose name gives the same package (its lock names ../Acme%20Payments-2.3.0.openapi.yaml): nothing was written. "
            + "A repository holds only one of the two: to replace it, delete the folder, then run the command again.\n", "--update");

    [Theory]
    [InlineData("src/Generated/AcmePayments", "Python")]
    [InlineData("src/Generated/AcmePayments", "Java")]
    [InlineData("src/generated/acme_payments", "Java")]
    [InlineData("src/main/java/generated/acmepayments", "Python")]
    public Task A_client_Kiota_wrote_in_another_language_in_the_folder_is_not_replaced(string folder, string found) =>
        RefusedAsync("http://127.0.0.1:9", "acme-payments", (folder, PackageLock(found, "acme-payments").Content),
            folder + "/ holds a client Kiota wrote in " + found + ", which the one asked would replace: nothing was written. Move it away, then run the command again.\n", "--update");

    [Fact]
    public async Task An_operation_of_the_lock_the_contract_no_longer_holds_is_named_with_the_option_to_go_on()
    {
        const string Contract = """{"openapi":"3.0.3","info":{"title":"acme-payments","version":"2.4.0"},"paths":{"/payments":{"get":{"operationId":"payments.list","responses":{"200":{"description":"ok"}}}}}}""";
        using var portal = new LocalAnswers(200, System.Text.Json.JsonSerializer.Serialize(new { name = "acme-payments", version = "2.4.0", content = Contract }));

        await RefusedAsync(portal.Address, "acme-payments", Lock("AcmePayments", Refunds),
            "the lock of Kiota keeps " + Refunds + ", which the contract no longer holds: nothing was written. "
            + "Name the operations to generate by their operationId: --ops refunds.create\n", "--update");
    }

    [Fact]
    public Task A_lock_a_merge_left_in_conflict_is_to_restore_or_delete() =>
        RefusedAsync("http://127.0.0.1:9", "acme-payments", ("src/Generated/AcmePayments", "<<<<<<< HEAD\n{}\n=======\n{}\n>>>>>>> main\n"),
            "src/Generated/AcmePayments/kiota-lock.json is not a lock Kiota wrote, or no longer is (a merge conflict?): nothing was written. "
            + "Restore it from git, or delete it to generate the client again, naming its operations with --ops.\n", "--update");

    private async Task RefusedAsync(string address, string api, (string Folder, string Content) kept, string message, params string[] options)
    {
        var folder = Directory.CreateDirectory(Path.Combine(repository.FullName, kept.Folder));
        var file = Path.Combine(folder.FullName, "kiota-lock.json");
        await File.WriteAllTextAsync(file, kept.Content, TestContext.Current.CancellationToken);

        var run = await CliRun.In(repository.FullName, ClientGenerateTests.Variables(address, ClientGenerateTests.MachinePath()), ["client", "generate", api, "--lang", LanguageOf(kept.Folder), .. options]);

        Assert.Equal((1, string.Empty, message), (run.ExitCode, run.Output, run.Errors));
        Assert.Equal([file], repository.EnumerateFiles("*", SearchOption.AllDirectories).Select(found => found.FullName));
        Assert.Equal(kept.Content, await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken));
    }

    /// <summary>The language of the clients of that folder: the one the command is asked.</summary>
    private static string LanguageOf(string folder) => folder.Split('/') switch
    {
        ["src", "generated", _] => "python",
        ["src", "main", ..] => "java",
        _ => "csharp",
    };

    /// <summary>The lock of a client of acme-payments in a language of packages, in its own folder.</summary>
    private static (string Folder, string Content) PackageLock(string language, string contract) =>
        (language == "java" ? "src/main/java/generated/acmepayments" : "src/generated/acme_payments", $$"""
        {
          "descriptionLocation": "../{{contract}}-2.3.0.openapi.yaml",
          "language": "{{language}}",
          "includePatterns": ["{{Refunds}}"],
          "excludePatterns": []
        }
        """);

    private static (string Folder, string Content) Lock(string client, string filter) => ("src/Generated/" + client, $$"""
        {
          "descriptionLocation": "../{{client}}-2.3.0.openapi.yaml",
          "includePatterns": ["{{filter}}"],
          "excludePatterns": []
        }
        """);
}
