using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The Java SDK repository Foundry initialises works as its CI runs it (P4.10): the pinned Kiota writes the client of the contract under
/// <c>src/main/java/&lt;client&gt;/client/generated/</c>, beside the files of the Java model; then the step <c>run</c> of the job <c>build</c> of its own
/// <c>ci.yml</c>, read from the file the pull request proposes: Maven compiles the client, then its test calls it on a Microcks that Testcontainers starts
/// with the contract of the repository. So for acme-payments 2.3.0, whose test calls its nominal example, for acme-ledger 1.0.0, whose contract has none, and
/// for a contract with dates and a null; the client and the test of a hostile contract compile (Microcks serves no name with a line break). The check « Code
/// généré intact » names a file changed by hand and lets the code of the team pass. Run with the proof of Kiota (trait <c>Category=KiotaProof</c>): it needs
/// the pinned Kiota, the Java and the Maven of the machine, and the network of Maven Central.
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "java")]
public sealed class JavaSdkRepositoryProofTests : IDisposable
{
    private const string Hostile = "Hostile\" --> </Description><Evil/> {{Project}} \\\n# injected: true";
    private const string Client = "src/main/java/acmepayments/client";

    private readonly SdkRepositoryFolder repository = new(Forge.GitHub, ClientLanguage.Java);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => repository.Dispose();

    // AC-01, AC-02
    [Theory]
    [InlineData("acme-payments", "2.3.0", "acme-payments-2.3.0.yaml", "answersTheExampleOfRefundsCreate")]
    [InlineData("acme-ledger", "1.0.0", "acme-ledger-1.0.0.yaml", "theClientIsAimedAtTheMock")]
    [InlineData("acme bookings coding: utf-7", "1.0.0", "acme-bookings-1.0.0.yaml", "answersTheExampleOfBookingsGet")]
    public async Task The_repository_of_the_pull_request_runs_the_step_of_its_own_CI(string api, string version, string contract, string test)
    {
        var files = await repository.InitialisedAsync(api, version, contract, Token);
        Assert.Contains("void " + test + "()", Assert.Single(files.All, file => file.Path.EndsWith("/MockTest.java", StringComparison.Ordinal)).Content, StringComparison.Ordinal);

        var step = Assert.Single(repository.Steps(files, "build"));
        Assert.Equal("mvn --batch-mode --no-transfer-progress verify", step.Command);
        var run = await repository.RunAsync(step, Token);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("Tests run: 1, Failures: 0, Errors: 0, Skipped: 0", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_client_and_the_test_of_a_hostile_contract_compile()
    {
        await repository.InitialisedAsync(Hostile, "1.0\"\n<v>", "sdk-hostile-1.0.yaml", Token);

        var run = await repository.RunAsync("mvn --batch-mode --no-transfer-progress verify -DskipTests", Token);

        Assert.True(run.ExitCode == 0, run.Output);
    }

    // AC-03
    [Fact]
    public async Task A_generated_file_changed_by_hand_fails_the_check_which_names_it_and_points_to_the_folder_of_the_team()
    {
        const string Refunds = Client + "/generated/payments/item/refunds/RefundsRequestBuilder.java";

        var check = await CheckedAsync(() => File.AppendAllText(repository.Place(Refunds), "// fixed by hand\n"));

        Assert.Equal(1, check.ExitCode);
        Assert.Contains($"::error file={Refunds},title=Code généré intact::{Refunds} (modifié)", check.Output, StringComparison.Ordinal);
        Assert.Contains(Client + "/custom/", check.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_code_of_the_team_passes_the_check()
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Client + "/custom/Refunds.java"), "package acmepayments.client.custom;\n\nfinal class Refunds {\n}\n"));

        Assert.True(check.ExitCode == 0, check.Output);
        Assert.Contains(Client + "/generated/ est ce que Kiota écrit", check.Output, StringComparison.Ordinal);
    }

    private Task<Cli.ProcessRun> CheckedAsync(Action change) => repository.CheckedAsync("generated-code", () =>
    {
        change();
        return Task.CompletedTask;
    }, null, Token);
}
