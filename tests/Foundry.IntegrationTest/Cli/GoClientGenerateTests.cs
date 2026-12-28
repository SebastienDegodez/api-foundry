using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>foundry client generate --lang go</c> (FR-410): the client is named by the module of the <c>go.mod</c> of the repository
/// the command runs in; without one, the command says so and writes nothing.
/// </summary>
public sealed class GoClientGenerateTests : IDisposable
{
    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public GoClientGenerateTests() => File.Copy(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), Path.Combine(repository.FullName, "contract.yaml"));

    public void Dispose() => repository.Delete(recursive: true);

    [Fact]
    public async Task The_code_imports_its_own_packages_by_the_module_of_the_project()
    {
        await File.WriteAllTextAsync(Path.Combine(repository.FullName, "go.mod"), "module github.com/acme/checkout\n\ngo 1.26\n", TestContext.Current.CancellationToken);

        var run = await GenerateAsync("en_US.UTF-8");

        Assert.True(run.ExitCode == 0, run.Described);
        Assert.StartsWith("Kiota " + ClientGenerateTests.Pinned() + " wrote the client of acme-payments 2.3.0 in internal/generated/acmepayments/ (AcmePaymentsClient).\n", run.Output, StringComparison.Ordinal);
        var client = await File.ReadAllTextAsync(Path.Combine(repository.FullName, "internal/generated/acmepayments/acme_payments_client.go"), TestContext.Current.CancellationToken);
        Assert.Contains("\npackage acmepayments\n", client, StringComparison.Ordinal);
        Assert.Contains("\"github.com/acme/checkout/internal/generated/acmepayments/payments\"", client, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en_US.UTF-8", "no go.mod here names the module of your project, and the code of a Go client imports its own packages by it: run the command at the root of the module, after go mod init if it is new. Nothing was written.")]
    [InlineData("fr_FR.UTF-8", "aucun go.mod d'ici ne nomme le module de votre projet, or le code d'un client Go importe ses propres paquets par lui : lancez la commande à la racine du module, après go mod init s'il est nouveau. Rien n'a été écrit.")]
    public async Task Without_a_go_mod_the_command_says_so_and_writes_nothing(string locale, string message)
    {
        var run = await GenerateAsync(locale);

        Assert.Equal((1, message + "\n"), (run.ExitCode, run.Errors));
        Assert.Equal(["contract.yaml"], repository.EnumerateFileSystemInfos().Select(entry => entry.Name));
    }

    private Task<CliRun> GenerateAsync(string locale) =>
        CliRun.In(repository.FullName, new Dictionary<string, string> { ["LANG"] = locale, ["PATH"] = ClientGenerateTests.MachinePath() },
            "client", "generate", "acme-payments", "--contract", "contract.yaml", "--lang", "go");
}
