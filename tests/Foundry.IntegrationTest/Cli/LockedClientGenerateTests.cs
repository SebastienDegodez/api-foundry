using System.Security.Cryptography;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry client generate &lt;api&gt; --ops &lt;operations&gt; --lang csharp</c> and <c>--update</c> (EP-004-S04, FR-401,
/// FR-405): the command line, run in temporary checkout-service repositories, asks a Foundry host started on a real port for
/// the contract its catalogue serves from the shared Microcks, and has the Kiota of the PATH write only the operations asked
/// with its lock <c>kiota-lock.json</c> (AC-01); an operation the contract does not name is refused before Kiota (AC-04). The
/// reproduction and the update run on acme-payments-lock, the reference contract of acme-payments 2.3.0 then 2.4.0 under a
/// name no other test imports, so that its version in force can move without changing the acme-payments the other tests
/// read: with 2.4.0 in force, the lock alone gives the code of 2.3.0 again, byte for byte, in another repository (AC-02);
/// <c>--update</c> moves the same operation to 2.4.0 (AC-03). A lock fixing a version the catalogue no longer serves is
/// refused, naming it and proposing <c>--update</c> (Q1); a lock written by another Kiota is warned of, then written again
/// (Q4). The Kiota the PATH holds must be the one Foundry pins.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class LockedClientGenerateTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Locked = "acme-payments-lock";

    private readonly DirectoryInfo karim = Directory.CreateTempSubdirectory("checkout-service-karim-");
    private readonly DirectoryInfo sofia = Directory.CreateTempSubdirectory("checkout-service-sofia-");

    public void Dispose()
    {
        karim.Delete(recursive: true);
        sofia.Delete(recursive: true);
    }

    // AC-01: only refunds.create is written, with the lock of Kiota naming acme-payments 2.3.0, its filter and the pinned Kiota.
    [Fact]
    public async Task Karim_generates_only_refunds_create_and_Kiota_locks_it_on_acme_payments_2_3_0()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        using var host = await StartedAsync(token);

        var run = await Generate(karim, host, "acme-payments", "--ops", "refunds.create");

        Assert.True(run.ExitCode == 0, run.Described);
        var generated = Path.Combine(karim.FullName, "src", "Generated", "AcmePayments");
        Assert.Contains("Kiota " + ClientGenerateTests.Pinned() + " wrote the client of acme-payments 2.3.0 in src/Generated/AcmePayments/ (AcmePaymentsClient).", run.Output, StringComparison.Ordinal);
        Assert.Equal(1, ClientGenerateTests.Operations(generated));
        Assert.Contains("public async Task<global::AcmePayments.Models.Refund> PostAsync(", await File.ReadAllTextAsync(Path.Combine(generated, "Payments", "Item", "Refunds", "RefundsRequestBuilder.cs"), token), StringComparison.Ordinal);
        Assert.Equal(("../AcmePayments-2.3.0.openapi.yaml", "/payments/{paymentId}/refunds#POST", ClientGenerateTests.Pinned()), await LockOf(generated, token));
        Assert.Equal(["src/Generated/AcmePayments"], Directory.EnumerateFileSystemEntries(Path.Combine(karim.FullName, "src", "Generated")).Select(entry => Relative(karim, entry)));
    }

    // AC-04: refunds.archive is not an operation of acme-payments 2.3.0: refused naming it, Kiota not run, nothing written.
    [Fact]
    public async Task An_operation_the_contract_does_not_name_is_refused_naming_it_and_nothing_is_written()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        using var host = await StartedAsync(token);

        var run = await Generate(karim, host, "acme-payments", "--ops", "refunds.archive");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Equal("no operation refunds.archive in the contract: nothing was written. Name each operation by its operationId (refunds.create).\n", run.Errors);
        Assert.Empty(karim.EnumerateFileSystemInfos());
    }

    // AC-02, AC-03: the lock reproduces 2.3.0 byte for byte while 2.4.0 is in force; --update moves the same operation to 2.4.0.
    [Fact]
    public async Task The_lock_gives_the_same_code_again_until_update_moves_its_operations_to_the_contract_in_force()
    {
        var token = TestContext.Current.CancellationToken;
        ImportLocked("2.3.0");
        using var host = await StartedAsync(token);
        var generated = Path.Combine("src", "Generated", "AcmePaymentsLock");

        var first = await Generate(karim, host, Locked, "--ops", "refunds.create");
        Assert.True(first.ExitCode == 0, first.Described);
        var pullRequest = Checksums(karim);

        // The contract in force moves to 2.4.0, which adds refundReference to refunds.create.
        ImportLocked("2.4.0");
        await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);

        // AC-02: Sofia's clone holds the lock alone; without --update the code of 2.3.0 comes back, byte for byte. Her lock
        // says it was written by an older Kiota: she is warned, and the pinned Kiota writes it again as Karim's.
        Directory.CreateDirectory(Path.Combine(sofia.FullName, generated));
        var karimsLock = await File.ReadAllTextAsync(Path.Combine(karim.FullName, generated, "kiota-lock.json"), token);
        await File.WriteAllTextAsync(Path.Combine(sofia.FullName, generated, "kiota-lock.json"),
            karimsLock.Replace("\"kiotaVersion\": \"" + ClientGenerateTests.Pinned() + "\"", "\"kiotaVersion\": \"1.39.0\"", StringComparison.Ordinal), token);
        var reproduced = await Generate(sofia, host, Locked);
        Assert.True(reproduced.ExitCode == 0, reproduced.Described);
        Assert.StartsWith("Warning: the lock of Kiota was written by Kiota 1.39.0; Kiota " + ClientGenerateTests.Pinned() + ", the version Foundry pins, writes the client and its lock again.\n",
            reproduced.Output, StringComparison.Ordinal);
        Assert.Contains("wrote the client of acme-payments-lock 2.3.0 in", reproduced.Output, StringComparison.Ordinal);
        Assert.Equal(pullRequest, Checksums(sofia));
        Assert.DoesNotContain(Directory.EnumerateFiles(sofia.FullName, "*.cs", SearchOption.AllDirectories), file => File.ReadAllText(file).Contains("RefundReference", StringComparison.Ordinal));
        var again = await Generate(karim, host, Locked);
        Assert.True(again.ExitCode == 0, again.Described);
        Assert.Equal(pullRequest, Checksums(karim));

        // AC-03: --update regenerates refunds.create from 2.4.0, with refundReference, and adds no other operation.
        var updated = await Generate(karim, host, Locked, "--update");
        Assert.True(updated.ExitCode == 0, updated.Described);
        Assert.Contains("wrote the client of acme-payments-lock 2.4.0 in", updated.Output, StringComparison.Ordinal);
        Assert.Contains("RefundReference", await File.ReadAllTextAsync(Path.Combine(karim.FullName, generated, "Models", "RefundRequest.cs"), token), StringComparison.Ordinal);
        Assert.Equal(("../AcmePaymentsLock-2.4.0.openapi.yaml", "/payments/{paymentId}/refunds#POST", ClientGenerateTests.Pinned()), await LockOf(Path.Combine(karim.FullName, generated), token));
        Assert.Equal(1, ClientGenerateTests.Operations(Path.Combine(karim.FullName, generated)));
        Assert.Equal(pullRequest.Keys, Checksums(karim).Keys);
    }

    // Q1: the lock fixes acme-payments 2.2.0, which the catalogue does not serve: refused naming it, --update proposed.
    [Fact]
    public async Task A_version_of_the_lock_the_catalogue_no_longer_serves_is_refused_naming_it()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        using var host = await StartedAsync(token);
        var folder = Directory.CreateDirectory(Path.Combine(karim.FullName, "src", "Generated", "AcmePayments"));
        await File.WriteAllTextAsync(Path.Combine(folder.FullName, "kiota-lock.json"), """
            {
              "descriptionLocation": "../AcmePayments-2.2.0.openapi.yaml",
              "includePatterns": ["/payments/{paymentId}/refunds#POST"],
              "excludePatterns": []
            }
            """, token);
        var before = Checksums(karim);

        var run = await Generate(karim, host, "acme-payments");

        Assert.True(run.ExitCode == 1, run.Described);
        Assert.Equal("acme-payments 2.2.0, the version the lock of Kiota fixes, is no longer served by the catalogue: nothing was written. "
            + "To generate from the contract in force: foundry client generate acme-payments --lang csharp --update\n", run.Errors);
        Assert.Equal(before, Checksums(karim));
    }

    private void ImportLocked(string version) => ImportPaymentsAs(infrastructure, Locked, version);

    /// <summary>
    /// Imports acme-payments at this version under a name of its own, so that its version in force can move without changing the
    /// acme-payments the other tests read.
    /// </summary>
    internal static void ImportPaymentsAs(SharedInfrastructure infrastructure, string name, string version)
    {
        var named = Directory.CreateTempSubdirectory("acme-payments-lock-");
        try
        {
            var contract = Path.Combine(named.FullName, name + "-" + version + ".yaml");
            var text = File.ReadAllText(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-" + version + ".yaml"));
            File.WriteAllText(contract, text.Replace("title: acme-payments\n", "title: " + name + "\n", StringComparison.Ordinal));
            infrastructure.ImportAsMainArtifact(contract, Path.GetFileName(contract));
        }
        finally
        {
            named.Delete(recursive: true);
        }
    }

    private static Task<CliRun> Generate(DirectoryInfo repository, ClientGenerateTests.ClientHost host, string api, params string[] options) =>
        CliRun.In(repository.FullName, ClientGenerateTests.Variables(host.Address, ClientGenerateTests.MachinePath()), ["client", "generate", api, "--lang", "csharp", .. options]);

    private Task<ClientGenerateTests.ClientHost> StartedAsync(CancellationToken token) => StartedAsync(infrastructure, token);

    /// <summary>The Foundry host the command line asks, its catalogue read from the shared Microcks.</summary>
    internal static async Task<ClientGenerateTests.ClientHost> StartedAsync(SharedInfrastructure infrastructure, CancellationToken token)
    {
        var host = new ClientGenerateTests.ClientHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        host.UseKestrel(0);
        host.StartServer();
        await host.Services.GetRequiredService<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), token);
        return host;
    }

    /// <summary>What the lock of Kiota says: the place of the contract, the paths included (one per line), the version of Kiota.</summary>
    internal static async Task<(string?, string, string?)> LockOf(string generated, CancellationToken token)
    {
        using var read = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(generated, "kiota-lock.json"), token));
        var root = read.RootElement;
        return (root.GetProperty("descriptionLocation").GetString(),
            string.Join("\n", root.GetProperty("includePatterns").EnumerateArray().Select(pattern => pattern.GetString())),
            root.GetProperty("kiotaVersion").GetString());
    }

    /// <summary>
    /// The SHA-256 of every file of the repository by its path, as a diff of git would compare them, none left out.
    /// </summary>
    internal static SortedDictionary<string, string> Checksums(DirectoryInfo repository) =>
        new(Directory.EnumerateFiles(repository.FullName, "*", SearchOption.AllDirectories)
            .ToDictionary(file => Relative(repository, file), file => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))), StringComparer.Ordinal);

    private static string Relative(DirectoryInfo repository, string path) => Path.GetRelativePath(repository.FullName, path).Replace('\\', '/');
}
