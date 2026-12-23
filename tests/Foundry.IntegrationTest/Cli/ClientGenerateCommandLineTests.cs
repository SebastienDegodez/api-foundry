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
        RefusedAsync("http://127.0.0.1:9", "acme-payments", ("AcmePayments", "<<<<<<< HEAD\n{}\n=======\n{}\n>>>>>>> main\n"),
            "src/Generated/AcmePayments/kiota-lock.json is not a lock Kiota wrote, or no longer is (a merge conflict?): nothing was written. "
            + "Restore it from git, or delete it to generate the client again, naming its operations with --ops.\n", "--update");

    private async Task RefusedAsync(string address, string api, (string Client, string Content) kept, string message, params string[] options)
    {
        var folder = Directory.CreateDirectory(Path.Combine(repository.FullName, "src", "Generated", kept.Client));
        var file = Path.Combine(folder.FullName, "kiota-lock.json");
        await File.WriteAllTextAsync(file, kept.Content, TestContext.Current.CancellationToken);

        var run = await CliRun.In(repository.FullName, ClientGenerateTests.Variables(address, ClientGenerateTests.MachinePath()), ["client", "generate", api, "--lang", "csharp", .. options]);

        Assert.Equal((1, string.Empty, message), (run.ExitCode, run.Output, run.Errors));
        Assert.Equal([file], repository.EnumerateFiles("*", SearchOption.AllDirectories).Select(found => found.FullName));
        Assert.Equal(kept.Content, await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken));
    }

    private static (string Client, string Content) Lock(string client, string filter) => (client, $$"""
        {
          "descriptionLocation": "../{{client}}-2.3.0.openapi.yaml",
          "includePatterns": ["{{filter}}"],
          "excludePatterns": []
        }
        """);
}
