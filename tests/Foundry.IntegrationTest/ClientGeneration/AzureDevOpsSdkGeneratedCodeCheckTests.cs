using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The check « Code généré intact » of the pipeline of an SDK repository on Azure Repos (EP-007): the steps of its job, read
/// from the <c>azure-pipelines.yml</c> the pull request of the initialisation proposes, run in a git repository that holds the
/// commit of a pull request, as <see cref="SdkGeneratedCodeCheckTests"/> does on GitHub. What differs is how an error is told:
/// a logging command of Azure Pipelines, which nothing of the pull request writes, neither a file name nor its contract quoted
/// by Kiota. Run with the proof of Kiota (trait <c>Category=KiotaProof</c>): it needs the pinned Kiota and the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "csharp")]
public sealed class AzureDevOpsSdkGeneratedCodeCheckTests : IDisposable
{
    private const string Generated = "src/AcmePayments.Client/Generated";
    private const string Custom = "src/AcmePayments.Client/Custom";
    private const string Contract = "contract/acme-payments.yaml";
    private const string Error = "##vso[task.logissue type=error";

    private readonly SdkRepositoryFolder repository = new(Forge.AzureDevOps);

    public void Dispose() => repository.Dispose();

    [Fact]
    public async Task The_code_Kiota_wrote_with_the_code_of_the_team_in_Custom_passes()
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Custom + "/RefundsExtensions.cs"), "namespace AcmePayments.Client;\n"));

        Assert.True(check.ExitCode == 0, check.Output);
        Assert.Empty(Commands(check));
    }

    [Theory]
    [InlineData("AcmePaymentsClient.cs", "modifié")]
    [InlineData("kiota-lock.json", "modifié")]
    [InlineData("Added.cs", "ajouté")]
    public async Task A_generated_file_changed_or_added_by_hand_fails_the_check_which_names_it(string name, string how)
    {
        var file = Generated + "/" + name;

        var check = await CheckedAsync(() => File.AppendAllText(repository.Place(file), "// by hand\n"));

        Assert.Equal(1, check.ExitCode);
        Assert.StartsWith($"{Error};sourcepath={file}]{file} ({how})", Assert.Single(Commands(check)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_contract_removed_fails_the_check_which_names_it()
    {
        var check = await CheckedAsync(() => File.Delete(repository.Place(Contract)));

        Assert.Equal(1, check.ExitCode);
        Assert.StartsWith(Error + "]" + Contract, Assert.Single(Commands(check)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task What_Kiota_quotes_of_a_contract_it_cannot_read_is_no_command_of_the_pipeline()
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Contract), "\"##vso[task.setvariable variable=injected]yes\"\n"));

        Assert.Equal(1, check.ExitCode);
        Assert.StartsWith(Error + "]Kiota", Assert.Single(Commands(check)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a\n##vso[task.setvariable variable=injected]yes.cs")]
    [InlineData("a\r\n##[section]injected.cs")]
    [InlineData("a];type=warning]$(touch injected) `touch injected`;%0A%AZP25.cs")]
    public async Task A_hostile_file_name_is_named_on_one_line_and_never_interpreted(string name)
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Generated + "/" + name), "x\n"));

        Assert.Equal(1, check.ExitCode);
        var command = Assert.Single(Commands(check));
        Assert.StartsWith(Error + ";sourcepath=" + Generated + "/a", command, StringComparison.Ordinal);
        // Azure Pipelines reads the properties up to the first closing bracket: none of the name ends them.
        Assert.DoesNotContain(";", command[(Error.Length + 1)..command.IndexOf(']', StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.False(File.Exists(repository.Place("injected")));
    }

    /// <summary>The commands Azure Pipelines reads in the output: a <c>##vso[</c> anywhere on a line, a <c>##[</c> at its start.</summary>
    private static List<string> Commands(ProcessRun check) =>
        [.. check.Output.Split('\n', '\r').Where(line => line.Contains("##vso[", StringComparison.Ordinal) || line.TrimStart().StartsWith("##[", StringComparison.Ordinal))];

    private Task<ProcessRun> CheckedAsync(Action change) => repository.CheckedAsync("generated_code", () =>
    {
        change();
        return Task.CompletedTask;
    }, null, TestContext.Current.CancellationToken);
}
