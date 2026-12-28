using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Python SDK repository Foundry initialises works as its CI runs it (P4.10): the pinned Kiota writes the client of the contract under
/// <c>src/&lt;client&gt;_client/generated/</c>, beside the files of the Python model; then each step <c>run</c> of the job <c>build</c> of its own
/// <c>ci.yml</c>, read from the file the pull request proposes, runs in order: pip installs the client, then its tests import every module of it and call
/// it on a Microcks that Testcontainers starts with the contract of the repository. So for acme-payments 2.3.0, whose test calls its nominal example, and
/// for acme-ledger 1.0.0, whose contract has none, and for a contract with dates, a null and a title that reads as an encoding; a hostile contract gives a client that installs and whose modules are all imported (Microcks serves no name with a line break). The check « Code
/// généré intact » names a file changed by hand and lets the code of the team pass. Run with the proof of Kiota (trait <c>Category=KiotaProof</c>): it needs the pinned Kiota
/// and the network of PyPI.
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "python")]
public sealed class PythonSdkRepositoryProofTests : IDisposable
{
    private const string Hostile = "Hostile\" --> </Description><Evil/> {{Project}} \\\n# injected: true";
    private const string Generated = "src/acme_payments_client/generated";

    private readonly SdkRepositoryFolder repository = new(Forge.GitHub, ClientLanguage.Python);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => repository.Dispose();

    // AC-01, AC-02
    [Theory]
    [InlineData("acme-payments", "2.3.0", "acme-payments-2.3.0.yaml", "test_refunds_create_answers_its_example")]
    [InlineData("acme-ledger", "1.0.0", "acme-ledger-1.0.0.yaml", "test_the_client_is_aimed_at_the_mock")]
    [InlineData("acme bookings coding: utf-7", "1.0.0", "acme-bookings-1.0.0.yaml", "test_bookings_get_answers_its_example")]
    public async Task The_repository_of_the_pull_request_runs_the_steps_of_its_own_CI(string api, string version, string contract, string test)
    {
        var files = await repository.InitialisedAsync(api, version, contract, Token);
        Assert.Contains("def " + test + "(mock)", Assert.Single(files.All, file => file.Path == "tests/test_mock.py").Content, StringComparison.Ordinal);

        var steps = repository.Steps(files, "build").Select(step => step.Command).ToList();
        Assert.Equal(["python -m pip install \".[test]\"", "python -m pytest"], steps);
        var installed = await repository.RunAsync(steps[0], Token);
        Assert.True(installed.ExitCode == 0, installed.Output);
        var tested = await repository.RunAsync(steps[1], Token);
        Assert.True(tested.ExitCode == 0, tested.Output);
        Assert.Contains("2 passed", tested.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_client_of_a_hostile_contract_is_installed_and_each_of_its_modules_imported()
    {
        await repository.InitialisedAsync(Hostile, "1.0\"\n<v>", "sdk-hostile-1.0.yaml", Token);

        var run = await repository.RunAsync("python -m pip install \".[test]\" && python -m pytest -k every_module", Token);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("1 passed", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_check_puts_the_imports_of_a_client_with_dates_in_the_order_Foundry_does()
    {
        var files = await repository.InitialisedAsync("acme bookings coding: utf-7", "1.0.0", "acme-bookings-1.0.0.yaml", Token);

        var check = await repository.CheckedAsync(files, "generated-code", () => File.WriteAllTextAsync(repository.Place("src/acme_bookings_coding_utf_7_client/custom/__init__.py"), "RETRIES = 3\n", Token), null, Token);

        Assert.True(check.ExitCode == 0, check.Output);
    }

    // AC-03
    [Fact]
    public async Task A_generated_file_changed_by_hand_fails_the_check_which_names_it_and_points_to_the_folder_of_the_team()
    {
        const string Refunds = Generated + "/payments/item/refunds/refunds_request_builder.py";

        var check = await CheckedAsync(() => File.AppendAllText(repository.Place(Refunds), "# fixed by hand\n"));

        Assert.Equal(1, check.ExitCode);
        Assert.Contains($"::error file={Refunds},title=Code généré intact::{Refunds} (modifié)", check.Output, StringComparison.Ordinal);
        Assert.Contains("src/acme_payments_client/custom/", check.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_code_of_the_team_passes_the_check()
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place("src/acme_payments_client/custom/__init__.py"), "RETRIES = 3\n"));

        Assert.True(check.ExitCode == 0, check.Output);
        Assert.Contains(Generated + "/ est ce que Kiota écrit", check.Output, StringComparison.Ordinal);
    }

    private Task<Cli.ProcessRun> CheckedAsync(Action change) => repository.CheckedAsync("generated-code", () =>
    {
        change();
        return Task.CompletedTask;
    }, null, Token);
}
