using Foundry.Application.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// How the Kiota of the PATH is run for a plan (EP-004-S04, FR-405), with a <c>kiota</c> of the test in the PATH that writes
/// down the arguments it receives and the contract it finds: each filter passed as one argument with its option, so that a
/// pattern is never read as an option nor a response file; the contract handed in a file Foundry creates, never one of the
/// repository nor the target of a link, removed after the run; the folders created for it removed when Kiota fails.
/// </summary>
public sealed class KiotaOnPathTests : IDisposable
{
    private const string ContractFile = "src/Generated/AcmePayments-2.3.0.openapi.yaml";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");
    private readonly DirectoryInfo tools = Directory.CreateTempSubdirectory("foundry-kiota-path-");

    public void Dispose()
    {
        repository.Delete(recursive: true);
        tools.Delete(recursive: true);
    }

    [Fact]
    public async Task Each_filter_is_one_argument_with_its_option_and_Kiota_reads_the_contract_from_the_file_of_the_plan()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0);

        await GenerateAsync(Plan(["/payments/{paymentId}/refunds#POST", "/payments/**"], ["/payments/{paymentId}/refunds#GET"]));

        Assert.Equal(
            ["generate", "-l", "csharp", "-d", ContractFile, "-o", "src/Generated/AcmePayments", "-c", "AcmePaymentsClient", "-n", "AcmePayments", "--clean-output", "--exclude-backward-compatible",
                "--include-path=/payments/{paymentId}/refunds#POST", "--include-path=/payments/**", "--exclude-path=/payments/{paymentId}/refunds#GET"],
            await File.ReadAllLinesAsync(Path.Combine(tools.FullName, "arguments"), TestContext.Current.CancellationToken));
        Assert.Equal("openapi: 3.0.3 # acme-payments 2.3.0", await File.ReadAllTextAsync(Path.Combine(tools.FullName, "contract"), TestContext.Current.CancellationToken));
        Assert.False(File.Exists(Path.Combine(repository.FullName, ContractFile)));
        Assert.True(File.Exists(Path.Combine(repository.FullName, "src", "Generated", "AcmePayments", "kiota-lock.json")));
    }

    [Fact]
    public async Task Kiota_runs_in_the_invariant_culture_whatever_the_language_of_the_machine()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0);

        await GenerateAsync(Plan([], []));

        Assert.Equal("1", (await File.ReadAllTextAsync(Path.Combine(tools.FullName, "invariant"), TestContext.Current.CancellationToken)).Trim());
    }

    [Fact]
    public async Task A_file_already_at_the_place_of_the_contract_is_refused_left_as_it_is_and_Kiota_does_not_run()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0);
        var mine = Path.Combine(repository.FullName, ContractFile);
        Directory.CreateDirectory(Path.GetDirectoryName(mine)!);
        await File.WriteAllTextAsync(mine, "Karim's own file", TestContext.Current.CancellationToken);

        var refused = await Assert.ThrowsAsync<ContractFileTakenException>(() => GenerateAsync(Plan([], [])));

        Assert.Equal(ContractFile, refused.File);
        Assert.Equal("Karim's own file", await File.ReadAllTextAsync(mine, TestContext.Current.CancellationToken));
        Assert.False(File.Exists(Path.Combine(tools.FullName, "arguments")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_link_at_the_place_of_the_contract_is_refused_and_its_target_is_left_as_it_is(bool targetExists)
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0);
        var target = Path.Combine(tools.FullName, "outside.txt");
        if (targetExists)
        {
            await File.WriteAllTextAsync(target, "outside the repository", TestContext.Current.CancellationToken);
        }
        var link = Path.Combine(repository.FullName, ContractFile);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        File.CreateSymbolicLink(link, target);

        await Assert.ThrowsAsync<ContractFileTakenException>(() => GenerateAsync(Plan([], [])));

        Assert.Equal(targetExists, File.Exists(target));
        Assert.Equal(targetExists ? "outside the repository" : null, targetExists ? await File.ReadAllTextAsync(target, TestContext.Current.CancellationToken) : null);
        Assert.NotNull(new FileInfo(link).LinkTarget);
        Assert.False(File.Exists(Path.Combine(tools.FullName, "arguments")));
    }

    [Fact]
    public async Task When_Kiota_fails_the_contract_and_the_folders_created_for_it_are_removed()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 1);

        var failed = await Assert.ThrowsAsync<ClientGenerationFailedException>(() => GenerateAsync(Plan([], [])));

        Assert.Equal(1, failed.ExitCode);
        Assert.Empty(repository.EnumerateFileSystemInfos());
    }

    [Fact]
    public async Task When_Kiota_fails_the_folders_that_were_there_stay()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 2);
        Directory.CreateDirectory(Path.Combine(repository.FullName, "src"));

        await Assert.ThrowsAsync<ClientGenerationFailedException>(() => GenerateAsync(Plan([], [])));

        Assert.Equal(["src"], repository.EnumerateFileSystemInfos().Select(entry => entry.Name));
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(repository.FullName, "src")));
    }

    private Task GenerateAsync(ApiClientPlanViewModel plan) =>
        ClientGenerationModule.GenerateAsync(plan, tools.FullName, repository.FullName, TestContext.Current.CancellationToken);

    private static ApiClientPlanViewModel Plan(IReadOnlyList<string> included, IReadOnlyList<string> excluded) =>
        new(ApiIdentity.Of("acme-payments", "2.3.0"), "openapi: 3.0.3 # acme-payments 2.3.0", "csharp", "AcmePaymentsClient", "AcmePayments", "src/Generated/AcmePayments", "1.40.0")
        {
            ContractFile = ContractFile,
            IncludePaths = included,
            ExcludePaths = excluded,
        };

    /// <summary>
    /// A <c>kiota</c> of the PATH that writes down its arguments, one per line, whether it runs in the invariant culture, and the
    /// contract it finds; on success, it writes the lock of the client as Kiota would, then ends with that exit code.
    /// </summary>
    private void FakeKiota(int exitCode)
    {
        var kiota = Path.Combine(tools.FullName, "kiota");
        var notes = tools.FullName;
        File.WriteAllText(kiota, $$"""
            #!/bin/sh
            for argument in "$@"; do printf '%s\n' "$argument"; done > '{{notes}}/arguments'
            echo "$DOTNET_SYSTEM_GLOBALIZATION_INVARIANT" > '{{notes}}/invariant'
            cat '{{ContractFile}}' > '{{notes}}/contract'
            if [ {{exitCode}} -eq 0 ]; then mkdir -p src/Generated/AcmePayments && echo '{}' > src/Generated/AcmePayments/kiota-lock.json; fi
            exit {{exitCode}}

            """);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(kiota, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static void SkipOnWindows() => Assert.SkipWhen(OperatingSystem.IsWindows(), "the kiota of the test is a shell script");
}
