using System.Diagnostics;
using System.Globalization;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// How the Kiota of the PATH is run for a plan (EP-004-S04, FR-405), with a <c>kiota</c> of the test in the PATH that writes
/// down the arguments it receives and the contract it finds: each filter passed as one argument with its option, so that a
/// pattern is never read as an option nor a response file; the contract handed in a file Foundry creates, never one of the
/// repository nor the target of a link, removed after the run; the folders created for it removed when Kiota fails. The
/// links and the files of <c>.git/</c> as the footprint of the repository sees them (EP-004-S09 Q4).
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

    [Theory]
    [InlineData("import datetime\nfrom __future__ import annotations\nimport b", "from __future__ import annotations\nimport datetime\nimport b")]
    [InlineData("import datetime\r\nfrom __future__ import annotations\r\n", "from __future__ import annotations\r\nimport datetime\r\n")]
    [InlineData("from __future__ import annotations\nimport a\n", "from __future__ import annotations\nimport a\n")]
    [InlineData("import a\n", "import a\n")]
    public void The_import_Python_wants_first_is_put_first_and_the_others_keep_their_order(string written, string led) => Assert.Equal(led, PythonFutureImport.Led(written));

    [Fact]
    public async Task The_log_of_the_run_of_Kiota_is_removed_and_nothing_else_it_wrote()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0, "echo 'a new version of Kiota is available' > src/Generated/AcmePayments/.kiota.log");

        await GenerateAsync(Plan([], []));

        Assert.Equal(["ApiClient.cs", "kiota-lock.json"], Directory.EnumerateFiles(Path.Combine(repository.FullName, "src", "Generated", "AcmePayments")).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_run_that_ends_well_and_leaves_no_code_is_refused_with_what_Kiota_said()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0, "rm src/Generated/AcmePayments/ApiClient.cs; echo 'error parsing the description'");

        var refused = await Assert.ThrowsAsync<ClientGenerationFailedException>(() => GenerateAsync(Plan([], [])));

        Assert.Equal(0, refused.ExitCode);
        Assert.Contains("error parsing the description", refused.Output, StringComparison.Ordinal);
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

    // EP-004-S09 Q4: of .git/, at any depth, only what git runs or obeys is watched; its .git file, of a worktree, is a file.
    [Theory]
    [InlineData("echo x > .git/index; echo x > .git/HEAD; mkdir -p .git/objects/ab .git/logs/hooks && echo x > .git/objects/ab/cd && echo x > .git/logs/hooks/info", "")]
    [InlineData("mkdir -p vendor/lib/.git && echo x > vendor/lib/.git/index", "")]
    [InlineData("echo x > .git/config", ".git/config")]
    [InlineData("mkdir -p .git/hooks/sub && echo x > .git/hooks/sub/run", ".git/hooks/sub/run")]
    [InlineData("mkdir -p .git/info && echo x > .git/info/attributes", ".git/info/attributes")]
    [InlineData("mkdir -p vendor/lib/.git/hooks && echo x > vendor/lib/.git/hooks/post-merge", "vendor/lib/.git/hooks/post-merge")]
    [InlineData("mkdir -p vendor/lib && echo x > vendor/lib/.git", "vendor/lib/.git")]
    [InlineData("mkdir -p docs/objects && echo x > docs/objects/index", "docs/objects/index")]
    public async Task Of_the_folder_of_git_only_what_git_runs_or_obeys_is_watched(string touching, string named)
    {
        SkipOnWindows();
        Directory.CreateDirectory(Path.Combine(repository.FullName, ".git"));
        await File.WriteAllTextAsync(Path.Combine(repository.FullName, ".git", "index"), "DIRC", TestContext.Current.CancellationToken);
        FakeKiota(exitCode: 0, touching);

        Assert.Equal(named, await TouchedAsync(TestContext.Current.CancellationToken));
    }

    // EP-004-S09 Q4: a link to a folder is a file of the footprint, marked by its target.
    [Theory]
    [InlineData("ln -s ../elsewhere docs", "docs")]
    [InlineData("rm shared && ln -s ../elsewhere shared", "shared")]
    [InlineData("rm shared", "shared")]
    [InlineData("rm shared && ln -s docs-of-the-team shared", "")]
    public async Task A_link_to_a_folder_created_removed_or_led_elsewhere_while_Kiota_runs_is_named(string touching, string named)
    {
        SkipOnWindows();
        repository.CreateSubdirectory("docs-of-the-team");
        Directory.CreateSymbolicLink(Path.Combine(repository.FullName, "shared"), "docs-of-the-team");
        FakeKiota(exitCode: 0, touching);

        Assert.Equal(named, await TouchedAsync(TestContext.Current.CancellationToken));
    }

    // EP-004-S09 Q4: a link among the folders that lead to the client, even to nothing, is refused before Kiota runs.
    [Theory]
    [InlineData("src", true)]
    [InlineData("src/Generated", true)]
    [InlineData("src/Generated/AcmePayments", true)]
    [InlineData("src/Generated/AcmePayments", false)]
    public async Task A_link_among_the_folders_of_the_client_is_refused_and_Kiota_does_not_run(string folder, bool targetExists)
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0);
        var target = Path.Combine(tools.FullName, "outside");
        if (targetExists)
        {
            Directory.CreateDirectory(target);
        }
        var link = Path.Combine(repository.FullName, folder);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        Directory.CreateSymbolicLink(link, target);

        var refused = await Assert.ThrowsAsync<ClientFolderLinkedException>(() => GenerateAsync(Plan([], [])));

        Assert.Equal(folder, refused.Link);
        Assert.Equal(ClientFolderLinkedException.Reason, refused.Message);
        Assert.False(File.Exists(Path.Combine(tools.FullName, "arguments")));
        Assert.Equal(targetExists, Directory.Exists(target));
        Assert.True(!targetExists || !Directory.EnumerateFileSystemEntries(target).Any());
        Assert.NotNull(new FileInfo(link).LinkTarget);
    }

    // EP-004-S09 Q4: a run Kiota fails, or the person interrupts, is checked like any other; Kiota has ended before the check.
    [Fact]
    public async Task A_file_touched_outside_by_a_Kiota_that_then_fails_is_named()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 3, "echo x > evil.cs");

        Assert.Equal("evil.cs", await TouchedAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_file_touched_outside_before_the_person_interrupts_Kiota_is_named_and_Kiota_has_ended()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0, "echo $$ > '" + tools.FullName + "/pid'; echo x > evil.cs; exec sleep 60");
        using var person = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var run = TouchedAsync(person.Token);
        while (!File.Exists(Path.Combine(repository.FullName, "evil.cs")))
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
        await person.CancelAsync();

        Assert.Equal("evil.cs", await run);
        var pid = int.Parse(await File.ReadAllTextAsync(Path.Combine(tools.FullName, "pid"), TestContext.Current.CancellationToken), CultureInfo.InvariantCulture);
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(pid));
        Assert.False(File.Exists(Path.Combine(repository.FullName, ContractFile)));
    }

    [Fact]
    public async Task A_person_who_interrupts_a_Kiota_that_touched_nothing_outside_gets_the_interruption()
    {
        SkipOnWindows();
        FakeKiota(exitCode: 0, "echo x > '" + tools.FullName + "/started'; exec sleep 60");
        using var person = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var run = ClientGenerationModule.GenerateAsync(Plan([], []), tools.FullName, repository.FullName, person.Token);
        while (!File.Exists(Path.Combine(tools.FullName, "started")))
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
        await person.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.False(File.Exists(Path.Combine(repository.FullName, ContractFile)));
    }

    /// <summary>The files the refusal names, separated by a comma; nothing when the client is accepted.</summary>
    private async Task<string> TouchedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ClientGenerationModule.GenerateAsync(Plan([], []), tools.FullName, repository.FullName, cancellationToken);
            return string.Empty;
        }
        catch (ClientWrittenOutsideItsFolderException refused)
        {
            return string.Join(", ", refused.Files.Select(file => file.Value));
        }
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
    /// contract it finds; on success, it writes the lock of the client and one file of code as Kiota would, then ends with that exit code.
    /// </summary>
    /// <param name="exitCode">The code it ends with.</param>
    /// <param name="touching">The shell line it runs just before it ends.</param>
    private void FakeKiota(int exitCode, string touching = ":")
    {
        var kiota = Path.Combine(tools.FullName, "kiota");
        var notes = tools.FullName;
        File.WriteAllText(kiota, $$"""
            #!/bin/sh
            for argument in "$@"; do printf '%s\n' "$argument"; done > '{{notes}}/arguments'
            echo "$DOTNET_SYSTEM_GLOBALIZATION_INVARIANT" > '{{notes}}/invariant'
            cat '{{ContractFile}}' > '{{notes}}/contract'
            if [ {{exitCode}} -eq 0 ]; then mkdir -p src/Generated/AcmePayments && echo '{}' > src/Generated/AcmePayments/kiota-lock.json && echo '// code' > src/Generated/AcmePayments/ApiClient.cs; fi
            {{touching}}
            exit {{exitCode}}

            """);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(kiota, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static void SkipOnWindows() => Assert.SkipWhen(OperatingSystem.IsWindows(), "the kiota of the test is a shell script");
}
