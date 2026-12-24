using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.ClientGeneration;
using Foundry.IntegrationTest.Containers;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --ops &lt;operations&gt; --lang python [--update]</c> (EP-004-S14, FR-401, FR-405,
/// FR-410): the command line, run in a temporary repository checkout-service, asks a Foundry host started on a real port for the
/// contract its catalogue serves from the shared Microcks, and has the Kiota of the PATH write the package acme_payments of the
/// operations asked, with its lock (AC-01). A Python program that gives no address then calls refunds.create with the nominal
/// example and is answered by the mock (AC-02). With 2.4.0 in force, the lock alone gives the code of 2.3.0 again, byte for byte
/// (AC-04), and <c>--update</c> moves it to 2.4.0 without touching what Karim wrote beside it, nor the .NET client of the same
/// API (AC-03). The Kiota the PATH holds must be the one Foundry pins.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class PythonClientGenerateTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Refunds = "/payments/{paymentId}/refunds#POST";

    /// <summary>acme-payments under a name no other test imports: its version in force moves.</summary>
    private const string Moving = "acme-payments-python";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public void Dispose() => repository.Delete(recursive: true);

    // AC-01, AC-02: only refunds.create is written, with its lock; without an address, its call is answered by the mock.
    [Fact]
    public async Task Karim_generates_the_Python_client_of_refunds_create_which_calls_the_mock_by_default()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        using var host = await LockedClientGenerateTests.StartedAsync(infrastructure, token);

        var run = await Generate(host, "acme-payments", "python", "--ops", "refunds.create");

        Assert.True(run.ExitCode == 0, run.Described);
        var packages = string.Join(' ', new PinnedKiota().PackagesOf(ClientLanguage.Python).Select(package => package.Name + "==" + package.Version));
        Assert.Equal("Kiota " + ClientGenerateTests.Pinned() + " wrote the client of acme-payments 2.3.0 in src/generated/acme_payments/ (AcmePaymentsClient).\n"
            + "Its packages, as Kiota lists them, for Python 3.10 or later: pip install " + packages + "\n", run.Output);
        var generated = Path.Combine(repository.FullName, "src", "generated", "acme_payments");
        Assert.Equal(["acme_payments"], Directory.EnumerateFileSystemEntries(Path.Combine(repository.FullName, "src", "generated")).Select(Path.GetFileName));
        Assert.Equal(["payments/item/refunds/refunds_request_builder.py: async def post("], Operations(generated));
        Assert.Equal(("../acme-payments-2.3.0.openapi.yaml", Refunds, ClientGenerateTests.Pinned()), await LockedClientGenerateTests.LockOf(generated, token));
        using var lockFile = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(generated, "kiota-lock.json"), token));
        Assert.Equal(("AcmePaymentsClient", "acme_payments", "Python"), (lockFile.RootElement.GetProperty("clientClassName").GetString(),
            lockFile.RootElement.GetProperty("clientNamespaceName").GetString(), lockFile.RootElement.GetProperty("language").GetString()));

        Write("src/checkout/refund.py", """
            import asyncio

            from acme_payments.acme_payments_client import AcmePaymentsClient
            from acme_payments.models.refund_request import RefundRequest
            from acme_payments.models.refund_request_reason import RefundRequest_reason
            from kiota_abstractions.authentication import AnonymousAuthenticationProvider
            from kiota_bundle.default_request_adapter import DefaultRequestAdapter


            async def refund():
                # No address given: the client aims at the first server of the contract, the mock of acme-payments.
                client = AcmePaymentsClient(DefaultRequestAdapter(AnonymousAuthenticationProvider()))
                return await client.payments.by_payment_id("pay_31Fz9c").refunds.post(
                    RefundRequest(amount=2500, currency="EUR", reason=RefundRequest_reason.CUSTOMER_REQUEST))


            refunded = asyncio.run(refund())
            print(refunded.refund_id, refunded.status.value)
            """);
        await using var python = await PythonConsumer.StartedAsync(repository, token);
        var called = await python.CallAsync("src/checkout/refund.py", token);

        Assert.True(called.ExitCode == 0, called.Output);
        Assert.Equal("rf_7Hk2Qa ACCEPTED", called.Output.Trim());
    }

    // AC-03, AC-04: the lock gives 2.3.0 again, byte for byte, while 2.4.0 is in force; --update moves to 2.4.0. What Karim wrote
    // beside the client, and the .NET client of the same API with its own lock, keep every byte.
    [Fact]
    public async Task The_lock_gives_the_same_Python_code_again_until_update_moves_it_and_touches_nothing_else()
    {
        var token = TestContext.Current.CancellationToken;
        LockedClientGenerateTests.ImportPaymentsAs(infrastructure, Moving, "2.3.0");
        using var host = await LockedClientGenerateTests.StartedAsync(infrastructure, token);
        var generated = Path.Combine(repository.FullName, "src", "generated", "acme_payments_python");
        Write("src/checkout/refunds_ext.py", "from acme_payments_python.models.refund import Refund\n\n\ndef accepted(refund: Refund) -> bool:\n    return refund.status is not None  # é\r\n");
        await GeneratedAsync(host, "python", "--ops", "refunds.create");
        await GeneratedAsync(host, "csharp", "--ops", "refunds.get");
        var reviewed = LockedClientGenerateTests.Checksums(repository);

        LockedClientGenerateTests.ImportPaymentsAs(infrastructure, Moving, "2.4.0");
        await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);

        // AC-04: the code is removed, its lock kept; twice, the same files come back.
        foreach (var file in Directory.EnumerateFiles(generated, "*.py", SearchOption.AllDirectories))
        {
            File.Delete(file);
        }
        Assert.Contains("acme-payments-python 2.3.0 in src/generated/acme_payments_python/", await GeneratedAsync(host, "python"), StringComparison.Ordinal);
        Assert.Equal(reviewed, LockedClientGenerateTests.Checksums(repository));
        await GeneratedAsync(host, "python");
        Assert.Equal(reviewed, LockedClientGenerateTests.Checksums(repository));

        // AC-03: --update moves the operation of the Python lock to 2.4.0, with refundReference, and nothing outside its folder.
        Assert.Contains("acme-payments-python 2.4.0 in src/generated/acme_payments_python/", await GeneratedAsync(host, "python", "--update"), StringComparison.Ordinal);
        Assert.Equal(("../acme-payments-python-2.4.0.openapi.yaml", Refunds, ClientGenerateTests.Pinned()), await LockedClientGenerateTests.LockOf(generated, token));
        Assert.Contains("refund_reference", await File.ReadAllTextAsync(Path.Combine(generated, "models", "refund_request.py"), token), StringComparison.Ordinal);
        Assert.Single(Operations(generated));
        var updated = LockedClientGenerateTests.Checksums(repository);
        Assert.Equal(reviewed.Keys, updated.Keys);
        Assert.All(reviewed.Where(file => !file.Key.StartsWith("src/generated/", StringComparison.Ordinal)), file => Assert.Equal(file.Value, updated[file.Key]));
    }

    // AC-01: refunds.archive is not an operation of acme-payments 2.3.0: refused naming it, nothing written, as in .NET.
    [Fact]
    public async Task An_operation_the_contract_does_not_name_is_refused_naming_it_and_nothing_is_written()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        using var host = await LockedClientGenerateTests.StartedAsync(infrastructure, token);

        var run = await Generate(host, "acme-payments", "python", "--ops", "refunds.archive");

        Assert.Equal((1, "no operation refunds.archive in the contract: nothing was written. Name each operation by its operationId (refunds.create).\n"), (run.ExitCode, run.Errors));
        Assert.Empty(repository.EnumerateFileSystemInfos());
    }

    private async Task<string> GeneratedAsync(ClientGenerateTests.ClientHost host, string language, params string[] options)
    {
        var run = await Generate(host, Moving, language, options);
        Assert.True(run.ExitCode == 0, run.Described);
        return run.Output;
    }

    private Task<CliRun> Generate(ClientGenerateTests.ClientHost host, string api, string language, params string[] options) =>
        CliRun.In(repository.FullName, ClientGenerateTests.Variables(host.Address, ClientGenerateTests.MachinePath()), ["client", "generate", api, "--lang", language, .. options]);

    private void Write(string path, string text)
    {
        var file = Path.Combine(repository.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    /// <summary>The operations of the client: the methods of each request builder that send a request.</summary>
    private static List<string> Operations(string generated) =>
        [.. Directory.EnumerateFiles(generated, "*_request_builder.py", SearchOption.AllDirectories)
            .SelectMany(file => File.ReadLines(file).Select(line => line.Trim()).Where(line => line.StartsWith("async def ", StringComparison.Ordinal))
                .Select(line => Path.GetRelativePath(generated, file).Replace('\\', '/') + ": " + line[..(line.IndexOf('(', StringComparison.Ordinal) + 1)]))
            .Order(StringComparer.Ordinal)];
}
