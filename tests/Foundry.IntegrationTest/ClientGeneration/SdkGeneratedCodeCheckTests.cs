using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The check « Code généré intact » of the CI of an SDK repository (EP-007): the steps of its job, read from the
/// <c>ci.yml</c> the pull request of the initialisation proposes, run in a git repository that holds the commit of a pull
/// request. The pinned Kiota generates again from the contract of the commit with the options Foundry wrote in the workflow: a
/// file of <c>Generated/</c> changed, added or removed by hand fails the check, named, and so does the lock; the code of
/// <c>Custom/</c> passes, as a regeneration by Foundry does. Run with the proof of Kiota (trait <c>Category=KiotaProof</c>): it
/// needs the pinned Kiota and the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof")]
public sealed class SdkGeneratedCodeCheckTests : IDisposable
{
    private const string Generated = "src/AcmePayments.Client/Generated";
    private const string Custom = "src/AcmePayments.Client/Custom";
    private const string Refunds = Generated + "/Payments/Item/Refunds/RefundsRequestBuilder.cs";
    private const string Lock = Generated + "/kiota-lock.json";
    private const string Contract = "contract/acme-payments.yaml";

    private const string Commit = "git add --all --force && git -c user.name=Lucas -c user.email=lucas@acme.example commit --quiet --no-verify --message change";

    private readonly SdkRepositoryFolder repository = new();

    public void Dispose() => repository.Dispose();

    // AC-01
    [Fact]
    public async Task A_generated_file_changed_by_hand_fails_the_check_which_names_it_and_points_to_Custom()
    {
        var check = await CheckedAsync(() => File.AppendAllText(repository.Place(Refunds), "// fixed by hand\n"));

        Refused(check, Refunds, "modifié");
        Assert.Contains(Custom + "/", check.Output, StringComparison.Ordinal);
    }

    // AC-02
    [Fact]
    public async Task The_code_of_the_team_in_Custom_passes()
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Custom + "/RefundsExtensions.cs"),
            "namespace AcmePayments.Client.Payments.Item.Refunds;\n\npublic partial class RefundsRequestBuilder;\n"));

        Passed(check);
    }

    // AC-03
    [Fact]
    public async Task The_lock_changed_by_hand_fails_the_check_which_names_it()
    {
        var check = await CheckedAsync(() => Rewrite(Lock, "AcmePaymentsClient", "PaymentsClient"));

        Refused(check, Lock, "modifié");
    }

    // AC-03: the options come from the workflow, so that a lock and a code that agree with each other are refused all the same.
    [Fact]
    public async Task The_code_generated_again_from_a_lock_changed_by_hand_fails_the_check()
    {
        var token = TestContext.Current.CancellationToken;
        var check = await CheckedAsync(async () =>
        {
            Rewrite(Lock, "AcmePaymentsClient", "PaymentsClient");
            var again = await ProcessRun.Of(ClientGenerateTests.Kiota(),
                ["generate", "-l", "csharp", "-d", Contract, "-o", Generated, "-c", "PaymentsClient", "-n", "AcmePayments.Client", "--clean-output", "--exclude-backward-compatible"],
                repository.Place(string.Empty), TimeSpan.FromMinutes(1), token);
            Assert.True(again.ExitCode == 0, again.Output);
        });

        Assert.Equal(1, check.ExitCode);
        Named(check, Lock, "modifié");
        Named(check, Generated + "/PaymentsClient.cs", "ajouté");
        Named(check, Generated + "/AcmePaymentsClient.cs", "supprimé");
    }

    [Fact]
    public async Task A_file_added_to_the_generated_code_fails_the_check_which_names_it()
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Generated + "/RefundsExtensions.cs"), "namespace AcmePayments.Client;\n"));

        Refused(check, Generated + "/RefundsExtensions.cs", "ajouté");
    }

    // The .gitignore of the pull request hides nothing.
    [Fact]
    public async Task A_generated_file_removed_and_ignored_fails_the_check_which_names_it()
    {
        var check = await CheckedAsync(() =>
        {
            File.Delete(repository.Place(Refunds));
            File.WriteAllText(repository.Place(".gitignore"), "RefundsRequestBuilder.cs\n");
        });

        Refused(check, Refunds, "supprimé");
    }

    [Fact]
    public async Task The_generated_folder_replaced_by_a_link_fails_the_check()
    {
        var check = await CheckedAsync(() =>
        {
            Directory.Move(repository.Place(Generated), repository.Place("src/Elsewhere"));
            Directory.CreateSymbolicLink(repository.Place(Generated), "../Elsewhere");
        });

        Assert.Equal(1, check.ExitCode);
        Named(check, Generated, "ajouté");
    }

    // git lists nothing of a submodule: the code moved to Custom/ and changed there would otherwise pass.
    [Fact]
    public async Task A_generated_folder_replaced_by_a_submodule_fails_the_check_which_names_its_files()
    {
        var check = await CheckedAsync(() => Directory.Move(repository.Place(Generated + "/Payments"), repository.Place(Custom + "/Payments")),
            "git update-index --add --cacheinfo 160000,1111111111111111111111111111111111111111," + Generated + "/Payments");

        Assert.Equal(1, check.ExitCode);
        Named(check, Refunds, "supprimé");
    }

    [Fact]
    public async Task A_folder_named_as_the_log_of_Kiota_fails_the_check()
    {
        var check = await CheckedAsync(() =>
        {
            Directory.CreateDirectory(repository.Place(Generated + "/.kiota.log"));
            File.WriteAllText(repository.Place(Generated + "/.kiota.log/Extension.cs"), "namespace AcmePayments.Client;\n");
        });

        Refused(check, Generated + "/.kiota.log/Extension.cs", "ajouté");
    }

    [Fact]
    public async Task A_contract_removed_fails_the_check_which_names_it()
    {
        var check = await CheckedAsync(() => File.Delete(repository.Place(Contract)));

        Assert.Equal(1, check.ExitCode);
        Assert.Contains(Contract, Assert.Single(Annotations(check)), StringComparison.Ordinal);
    }

    // A contract or a version of Kiota changed without a regeneration: the lock is no longer the one Kiota writes.
    [Fact]
    public async Task The_contract_changed_without_a_regeneration_fails_the_check_which_names_the_lock()
    {
        var check = await CheckedAsync(() => Rewrite(Contract, "amount: 2500", "amount: 2600"));

        Refused(check, Lock, "modifié");
        Assert.Contains(Contract, check.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_contract_Kiota_cannot_read_fails_the_check_which_names_it()
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Contract), "::error::not a contract\n"));

        Assert.Equal(1, check.ExitCode);
        Assert.Contains(Contract, Assert.Single(Annotations(check)), StringComparison.Ordinal);
    }

    // The name of a file is the pull request's: it never writes a line, nor a command of the workflow, of its own.
    [Theory]
    [InlineData("a\n::error::injected.cs")]
    [InlineData("a\r\n##[add-mask]injected.cs")]
    [InlineData("$(touch injected) `touch injected`;%0A::error::injected.cs")]
    public async Task A_hostile_file_name_is_named_on_one_line_and_never_interpreted(string name)
    {
        var check = await CheckedAsync(() => File.WriteAllText(repository.Place(Generated + "/" + name), "x\n"));

        Assert.Equal(1, check.ExitCode);
        var annotation = Assert.Single(Annotations(check));
        Assert.StartsWith("::error file=" + Generated + "/", annotation, StringComparison.Ordinal);
        Assert.DoesNotContain("%0A::error", annotation, StringComparison.Ordinal);
        Assert.DoesNotContain(check.Output.Split('\n', '\r'), line => line.TrimStart().StartsWith("##[", StringComparison.Ordinal));
        Assert.False(File.Exists(repository.Place("injected")));
    }

    // A regeneration by Foundry changes the contract, the code and the lock together.
    [Fact]
    public async Task A_regeneration_by_Foundry_from_another_contract_passes()
    {
        var token = TestContext.Current.CancellationToken;
        var next = (await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/kiota-client/acme-payments-2.3.0.yaml"), token))
            .Replace("operationId: refunds.list", "operationId: refunds.all", StringComparison.Ordinal)
            .Replace("The refunds of the payment", "Every refund of the payment", StringComparison.Ordinal);

        var check = await CheckedAsync(async () =>
        {
            var before = await File.ReadAllTextAsync(repository.Place(Lock), token);
            Directory.Delete(repository.Place(Generated), recursive: true);
            await repository.InitialisedAsync(new SdkContract(ApiIdentity.Of("acme-payments", "2.3.0"), next), token);
            Assert.NotEqual(before, await File.ReadAllTextAsync(repository.Place(Lock), token));
        });

        Passed(check);
    }

    [Fact]
    public async Task The_log_of_Kiota_and_the_line_endings_the_team_chose_pass()
    {
        var check = await CheckedAsync(() =>
        {
            File.WriteAllText(repository.Place(Generated + "/.kiota.log"), "a log\n");
            File.WriteAllText(repository.Place(".gitattributes"), "* text=auto eol=crlf\n");
        });

        Passed(check);
    }

    private static void Passed(ProcessRun check)
    {
        Assert.True(check.ExitCode == 0, check.Output);
        Assert.Empty(Annotations(check));
    }

    /// <summary>The check failed and names this file, and no other.</summary>
    private static void Refused(ProcessRun check, string file, string how)
    {
        Assert.Equal(1, check.ExitCode);
        Named(check, file, how);
        Assert.Single(Annotations(check));
    }

    private static void Named(ProcessRun check, string file, string how) =>
        Assert.Contains(Annotations(check), line => line.StartsWith($"::error file={file},title=Code généré intact::{file} ({how})", StringComparison.Ordinal));

    /// <summary>The errors GitHub Actions reads in the output: none between a <c>::stop-commands::</c> and its token.</summary>
    private static List<string> Annotations(ProcessRun check)
    {
        const string stop = "::stop-commands::";
        var (read, silence) = (new List<string>(), (string?)null);
        foreach (var line in check.Output.Split('\n', '\r'))
        {
            if (silence is not null)
            {
                silence = line == "::" + silence + "::" ? null : silence;
            }
            else if (line.StartsWith(stop, StringComparison.Ordinal))
            {
                silence = line[stop.Length..];
            }
            else if (line.StartsWith("::", StringComparison.Ordinal))
            {
                read.Add(line);
            }
        }

        return read;
    }

    private Task<ProcessRun> CheckedAsync(Action change, string? staged = null) => CheckedAsync(() =>
    {
        change();
        return Task.CompletedTask;
    }, staged);

    /// <summary>
    /// The check on the commit of a pull request that makes this change on the repository of acme-payments 2.3.0, and what
    /// only the index of git can hold (<paramref name="staged"/>).
    /// </summary>
    private async Task<ProcessRun> CheckedAsync(Func<Task> change, string? staged = null)
    {
        var token = TestContext.Current.CancellationToken;
        var files = await repository.InitialisedAsync("acme-payments", "2.3.0", "acme-payments-2.3.0.yaml", token);
        var steps = SdkRepositoryFolder.Steps(files, "generated-code");
        await SucceededAsync(new CiStep("git init --quiet && " + Commit, []), token);
        await change();
        // Checked out again, as the CI does: with the line endings the repository asks for.
        var commit = staged is null ? Commit : Commit.Replace(" && ", " && " + staged + " && ", StringComparison.Ordinal);
        await SucceededAsync(new CiStep(commit + " && git rm -r --quiet --cached . && git reset --quiet --hard", []), token);
        foreach (var step in steps.Take(steps.Count - 1))
        {
            await SucceededAsync(step, token);
        }

        return await repository.RunAsync(steps[^1], token);
    }

    private async Task SucceededAsync(CiStep step, CancellationToken token)
    {
        var run = await repository.RunAsync(step, token);
        Assert.True(run.ExitCode == 0, run.Output);
    }

    private void Rewrite(string file, string text, string by)
    {
        var before = File.ReadAllText(repository.Place(file));
        Assert.Contains(text, before, StringComparison.Ordinal);
        File.WriteAllText(repository.Place(file), before.Replace(text, by, StringComparison.Ordinal));
    }
}
