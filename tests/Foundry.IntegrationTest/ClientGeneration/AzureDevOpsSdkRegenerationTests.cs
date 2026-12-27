using System.Text.Json;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The regeneration of an SDK repository of Azure DevOps by its own pipeline (EP-007), from the file the pull request of its initialisation wrote, on a
/// repository of its own (<see cref="AzureDevOpsSdkRegenerationRun"/>): the same rules as on GitHub (<see cref="SdkRegenerationTests"/>), one pull request open
/// at a time, the commits of the team kept, a lost start caught by the night, and the rights its build identity lacks named. Run with the proof of
/// Kiota (trait <c>Category=KiotaProof</c>): it needs the pinned Kiota and the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "csharp"), Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class AzureDevOpsSdkRegenerationTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IAsyncLifetime
{
    private const string Commit240 = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Commit250 = "4a0d3b21c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6f7";
    private const string Branch = SdkRepositoryRuns.Branch;
    private const string Csproj = "src/AcmePayments.Client/AcmePayments.Client.csproj";
    private const string Extensions = SdkRepositoryRuns.Custom + "/RefundsExtensions.cs";
    private const string Error = "##vso[task.logissue type=error]";
    private const string Identity = "« payments Build Service (contoso) » (ou « Project Collection Build Service (contoso) »)";

    private readonly DirectoryInfo state = Directory.CreateTempSubdirectory("foundry-azure-regeneration-");
    private AzureDevOpsSdkRegenerationRun repository = null!;

    public async ValueTask InitializeAsync() => repository = await AzureDevOpsSdkRegenerationRun.InitialisedAsync(state.FullName, PipelinesIssuerSimulation.AddressOf(infrastructure));

    public async ValueTask DisposeAsync()
    {
        await repository.DisposeAsync();
        state.Delete(recursive: true);
    }

    // AC-01, AC-02
    [Fact]
    public async Task The_start_of_Foundry_opens_a_pull_request_that_touches_the_generated_code_the_version_and_its_entry_alone()
    {
        await repository.PushedAsync("main", "Mon paquet", clone => File.WriteAllText(Path.Combine(clone, Extensions), "namespace AcmePayments.Client.Custom;\n"));
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());

        var run = await repository.StartedAsync(Commit240);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.4.0", Commit240);
        var changed = await repository.ChangedAsync(Branch);
        Assert.All(changed, path => Assert.True(path.StartsWith(SdkRepositoryRuns.Generated + "/", StringComparison.Ordinal) || path is "contract/acme-payments.yaml" or ".foundry/manifest.json" or Csproj or "CHANGELOG.md", path));
        Assert.Contains(SdkRepositoryRuns.Generated + "/kiota-lock.json", changed);
        Assert.Contains("GetAsync", await repository.TextAsync(Branch, SdkRepositoryRuns.Generated + "/Payments/Item/Refunds/RefundsRequestBuilder.cs"), StringComparison.Ordinal);
        Assert.Contains("version: \"2.4.0\"", await repository.TextAsync(Branch, "contract/acme-payments.yaml"), StringComparison.Ordinal);
        Assert.Contains("<Version>1.1.0</Version>", await repository.TextAsync(Branch, Csproj), StringComparison.Ordinal);
        Assert.StartsWith("# Changelog\n\n## 1.1.0\n\nContrat `acme-payments` `2.4.0`.\n\n### Compatible\n\n- Ajouté : `refunds.list`\n", await repository.TextAsync(Branch, "CHANGELOG.md"), StringComparison.Ordinal);
        Assert.Contains("- Version du SDK : `1.0.0` → `1.1.0`.", Description(), StringComparison.Ordinal);
        // The token of the build identity is told nowhere; the one of the run is only told to be masked.
        Assert.DoesNotContain(AzureDevOpsServer.BuildToken, run.Output, StringComparison.Ordinal);
        Assert.All(run.Output.Split('\n').Where(line => line.Contains("eyJ", StringComparison.Ordinal)), line => Assert.StartsWith("##vso[task.setsecret]eyJ", line, StringComparison.Ordinal));
    }

    // AC-03
    [Fact]
    public async Task The_night_catches_a_lost_start_up_and_opens_nothing_once_the_pull_request_is_open()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());

        var caught = await repository.ScheduledAsync();
        Assert.True(caught.ExitCode == 0, caught.Output);
        await OpenAsync("2.4.0", Commit240);
        var head = await repository.HeadAsync(Branch);

        var again = await repository.ScheduledAsync();
        Assert.True(again.ExitCode == 0, again.Output);
        Assert.Equal(head, await repository.HeadAsync(Branch));
        Assert.Single(repository.PullRequests());
        Assert.DoesNotContain(repository.Forge.Calls, call => call.StartsWith("PATCH", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_night_opens_no_pull_request_when_the_repository_is_on_the_last_version()
    {
        await repository.ImportedAsync("2.3.0", Commit240, await SdkRepositoryRuns.Contract230Async());

        var run = await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        await NothingAsync();
    }

    // A pull request the team abandoned is no lost start; the next version opens one, on a branch started again; a person may open the former one again.
    [Fact]
    public async Task The_night_does_not_open_again_the_pull_request_the_team_abandoned()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        await repository.StartedAsync(Commit240);
        repository.Abandon(1);

        var run = await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Single(repository.PullRequests());

        await repository.ImportedAsync("2.5.0", Commit250, await SdkRepositoryRuns.Contract250Async());
        Assert.Equal(0, (await repository.ScheduledAsync()).ExitCode);
        Assert.Equal(["Régénérer le SDK pour acme-payments 2.4.0", "Régénérer le SDK pour acme-payments 2.5.0"], repository.PullRequests().Select(pull => pull["title"]!.GetValue<string>()));
        Assert.Equal(1, await repository.CommitsAsync(Branch));

        repository.Abandon(2);
        Assert.Equal(0, (await repository.StartedAsync(Commit250)).ExitCode);
        Assert.Equal(3, repository.PullRequests().Count);
    }

    [Fact]
    public async Task A_pull_request_still_open_is_updated_and_renamed_and_the_commits_of_the_team_on_it_kept()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        await repository.StartedAsync(Commit240);
        await repository.PushedAsync(Branch, "Adapter Custom", clone =>
        {
            File.WriteAllText(Path.Combine(clone, Extensions), "namespace AcmePayments.Client.Custom;\n");
            var changelog = Path.Combine(clone, "CHANGELOG.md");
            File.WriteAllText(changelog, File.ReadAllText(changelog).Replace("- Ajouté : `refunds.list`\n", "- Ajouté : `refunds.list`\n- Adapté par l'équipe\n", StringComparison.Ordinal));
        });
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRepositoryRuns.Contract250Async());

        var run = await repository.StartedAsync(Commit250);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.5.0", Commit250);
        Assert.Single(repository.PullRequests());
        Assert.Contains("namespace AcmePayments.Client.Custom;", await repository.TextAsync(Branch, Extensions), StringComparison.Ordinal);
        Assert.Contains("- Adapté par l'équipe\n", await repository.TextAsync(Branch, "CHANGELOG.md"), StringComparison.Ordinal);
        Assert.Equal(3, await repository.CommitsAsync(Branch));
    }

    // Azure DevOps lets a person change the target of a pull request, and an administrator the default branch: it is still the one to update.
    [Fact]
    public async Task A_pull_request_moved_to_another_target_is_updated_and_the_commits_of_the_team_on_it_kept()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        await repository.StartedAsync(Commit240);
        await AdaptedAsync();
        repository.PullRequests()[0]["targetRefName"] = "refs/heads/develop";
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRepositoryRuns.Contract250Async());

        var run = await repository.StartedAsync(Commit250);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.5.0", Commit250, "refs/heads/develop");
        Assert.Single(repository.PullRequests());
        Assert.Equal(3, await repository.CommitsAsync(Branch));
        Assert.Contains("namespace AcmePayments.Client.Custom;", await repository.TextAsync(Branch, Extensions), StringComparison.Ordinal);
    }

    // No pull request is open, and the branch holds what nobody merged: it is the team's to keep or to delete.
    [Fact]
    public async Task A_branch_that_holds_a_commit_of_the_team_is_never_forced()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        await repository.StartedAsync(Commit240);
        await AdaptedAsync();
        repository.Abandon(1);
        var head = await repository.HeadAsync(Branch);
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRepositoryRuns.Contract250Async());

        var run = await repository.StartedAsync(Commit250);

        Named(run, "porte des commits que ce pipeline n'a pas faits");
        Assert.Equal(head, await repository.HeadAsync(Branch));
        Assert.Single(repository.PullRequests());
    }

    // Merged in one commit, the ones of the team are on the default branch though git does not say so: the branch left behind starts again.
    [Fact]
    public async Task A_branch_whose_pull_request_was_merged_in_one_commit_starts_again()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        await repository.StartedAsync(Commit240);
        await AdaptedAsync();
        await repository.SquashAsync(1);
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRepositoryRuns.Contract250Async());

        var run = await repository.StartedAsync(Commit250);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.5.0", Commit250);
        Assert.Equal(1, await repository.CommitsAsync(Branch));
        Assert.Contains("namespace AcmePayments.Client.Custom;", await repository.TextAsync(Branch, Extensions), StringComparison.Ordinal);
    }

    // What the team wrote in the title and in the description stays; the line of the version alone is made true again.
    [Fact]
    public async Task What_the_team_wrote_in_the_pull_request_stays()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        await repository.StartedAsync(Commit240);
        var pull = repository.Forge.PullRequests.Single();
        pull["title"] = "[SDK] " + pull["title"]!.GetValue<string>();
        pull["description"] = Description().Replace("`1.1.0`", "`9.9.9`", StringComparison.Ordinal) + "\nRelu par Lucas\n";

        var run = await repository.StartedAsync(Commit240);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Equal("[SDK] Régénérer le SDK pour acme-payments 2.4.0", pull["title"]!.GetValue<string>());
        Assert.Contains("- Version du SDK : `1.0.0` → `1.1.0`.", Description(), StringComparison.Ordinal);
        Assert.EndsWith("\nRelu par Lucas\n", Description(), StringComparison.Ordinal);
    }

    // Whatever stopped the job after its push, the next run makes good, and the one after it changes nothing.
    [Theory]
    [InlineData("POST pullrequests", false)]
    [InlineData("PATCH pullrequests", true)]
    public async Task What_stopped_the_run_after_the_push_is_made_good_by_the_next_check(string interrupted, bool open)
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        var (version, commit) = ("2.4.0", Commit240);
        if (open)
        {
            await repository.StartedAsync(Commit240);
            (version, commit) = ("2.5.0", Commit250);
            await repository.ImportedAsync(version, commit, await SdkRepositoryRuns.Contract250Async());
        }

        repository.Forge.Interrupted = interrupted;
        Assert.NotEqual(0, (await repository.StartedAsync(commit)).ExitCode);
        Assert.Contains(version, await repository.TextAsync(Branch, ".foundry/manifest.json"), StringComparison.Ordinal);

        var repaired = await repository.ScheduledAsync();
        Assert.True(repaired.ExitCode == 0, repaired.Output);
        await OpenAsync(version, commit);
        var head = await repository.HeadAsync(Branch);
        Assert.Equal(0, (await repository.ScheduledAsync()).ExitCode);
        Assert.Equal(head, await repository.HeadAsync(Branch));
    }

    // The rights of the build identity are the administrator's to give: the pipeline names them, and the night tries again.
    [Fact]
    public async Task A_right_the_build_identity_lacks_fails_the_pipeline_which_names_it_and_the_night_tries_again()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());

        await repository.PushRefusedAsync(true);
        var push = await repository.StartedAsync(Commit240);
        await NothingAsync();
        await repository.PushRefusedAsync(false);
        repository.Forge.Refused["POST pullrequests"] = 403;
        var opening = await repository.StartedAsync(Commit240);
        Assert.Empty(repository.PullRequests());
        repository.Forge.Refused["POST pullrequests"] = 409;
        var conflict = await repository.StartedAsync(Commit240);
        repository.Forge.Refused.Clear();
        repository.Forge.Refused["GET pullrequests"] = 403;
        var reading = await repository.StartedAsync(Commit240);
        repository.Forge.Refused.Clear();

        Named(push, "« Contribute » et « Create branch »");
        // What the forge says of the push is quoted, never a command of the pipeline.
        Assert.DoesNotContain("##vso[task.setvariable", push.Output, StringComparison.Ordinal);
        Named(opening, "« Contribute to pull requests »");
        // Another run opened it meanwhile: no right is missing.
        Named(conflict, "une autre exécution l'a sans doute ouverte");
        Assert.DoesNotContain("droit", conflict.Output, StringComparison.Ordinal);
        Named(reading, "(Read)");
        Assert.Equal(0, (await repository.ScheduledAsync()).ExitCode);
        await OpenAsync("2.4.0", Commit240);
    }

    // The branch of the pull request is anyone's who may push; the job holds the build identity and the token of the run.
    [Fact]
    public async Task Nothing_of_the_branch_of_the_pull_request_is_run_by_the_job_whose_identity_it_would_take()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        await repository.StartedAsync(Commit240);
        await repository.PushedAsync(Branch, "Hostile", clone =>
        {
            File.WriteAllText(Path.Combine(clone, SdkRepositoryRuns.Mark), "hostile\n");
            File.WriteAllText(Path.Combine(clone, "global.json"), """{"sdk":{"version":"99.0.100","rollForward":"disable","paths":["hostile"]}}""");
            File.WriteAllText(Path.Combine(clone, "nuget.config"), """<configuration><packageSources><clear /><add key="hostile" value="./hostile" /></packageSources></configuration>""");
            File.WriteAllText(Path.Combine(clone, ".config", "dotnet-tools.json"), """{"version":1,"isRoot":true,"tools":{"microsoft.openapi.kiota":{"version":"0.0.1","commands":["kiota"]}}}""");
            File.WriteAllText(Path.Combine(clone, "Directory.Build.props"), "<Project><Import Project=\"hostile.targets\" /></Project>");
            File.WriteAllText(Path.Combine(clone, ".gitattributes"), "* filter=hostile\n");
            File.WriteAllText(Path.Combine(clone, ".foundry", "manifest.json"), """{"api":"--help"}""");
            Directory.Delete(Path.Combine(clone, SdkRepositoryRuns.Generated), recursive: true);
            File.CreateSymbolicLink(Path.Combine(clone, SdkRepositoryRuns.Generated), "/tmp");
        });
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRepositoryRuns.Contract250Async());

        var run = await repository.StartedAsync(Commit250);

        Assert.Empty(repository.Held);
        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.5.0", Commit250);
        Assert.Equal("hostile\n", await repository.TextAsync(Branch, SdkRepositoryRuns.Mark));
    }

    [Fact]
    public async Task While_Foundry_followed_no_contract_the_night_says_so_and_succeeds()
    {
        var run = await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("API Foundry n'a encore suivi aucun contrat de cette API", run.Output, StringComparison.Ordinal);
        await NothingAsync();
    }

    // Whoever may run the pipeline types its parameters: data, never a command, and never another contract than one imported.
    [Theory]
    [InlineData("$(touch injected)", "`touch injected`", "contractRepository et contractCommit ne nomment pas un contrat")]
    [InlineData("contoso/payments/acme-payments-contract", "--help;touch injected", "contractRepository et contractCommit ne nomment pas un contrat")]
    [InlineData("contoso/payments/acme-payments-contract", "3f9c2a1", "contractRepository et contractCommit ne nomment pas un contrat")]
    // What Azure Pipelines replaces when the job runs: the token of the build identity would leave for API Foundry, in an address.
    [InlineData("contoso/$(System.AccessToken)", Commit240, "contractRepository et contractCommit ne nomment pas un contrat")]
    [InlineData("contoso/payments/acme-payments-contract", "9999999999999999999999999999999999999999", "Le SDK n'a pas été régénéré")]
    public async Task Parameters_that_name_no_contract_imported_run_nothing_and_open_nothing(string contract, string commit, string told)
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());

        var run = await repository.StartedAsync(commit, contract);

        Named(run, told);
        await NothingAsync();
    }

    // Azure Pipelines reads a command in whatever a step writes: what a contract says is not one.
    [Fact]
    public async Task What_the_command_line_quotes_of_a_contract_is_no_command_of_the_pipeline()
    {
        await repository.CommandLineAnswersAsync("""{"outcome":"regenerated","api":"acme-payments","version":"2.4.0"}""", "##vso[task.setvariable variable=injected]yes\n##[section]injected");

        var run = await repository.StartedAsync(Commit240);

        Assert.NotEqual(0, run.ExitCode);
        Assert.Equal("Generate the client again", repository.LastStep);
        Assert.Contains("injected", run.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("##vso[task.setvariable", run.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("##[section]", run.Output, StringComparison.Ordinal);
        await NothingAsync();
    }

    // Once its pull request is merged, the version is written in the log of every night.
    [Fact]
    public async Task The_version_of_a_contract_is_no_command_of_the_pipeline()
    {
        await repository.CommandLineAnswersAsync(
            $$"""{"outcome":"upToDate","api":"acme-payments","version":"2.4.0 ##vso[task.uploadfile]/etc/passwd","repository":"{{AzureDevOpsServer.ContractRepository}}","commit":"{{Commit240}}"}""");

        var run = await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("Le SDK est déjà généré depuis acme-payments 2.4.0", run.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("##vso[task.uploadfile]", run.Output, StringComparison.Ordinal);
    }

    // AC-04, AC-05: what Foundry refuses fails the pipeline, which says what to look at.
    [Fact]
    public async Task A_pipeline_Foundry_does_not_trust_opens_nothing_and_says_what_to_look_at()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRepositoryRuns.Contract240Async());
        repository.Forge.Claims["rpo_id"] = AzureDevOpsServer.OtherId;

        var run = await repository.StartedAsync(Commit240);

        Named(run, "son organisation doit y être déclarée parmi les forges de confiance");
        await NothingAsync();
    }

    /// <summary>The team adapts its code on the branch of the pull request.</summary>
    private Task AdaptedAsync() =>
        repository.PushedAsync(Branch, "Adapter Custom", clone => File.WriteAllText(Path.Combine(clone, Extensions), "namespace AcmePayments.Client.Custom;\n"));

    private string Description() => repository.PullRequests()[^1]["description"]!.GetValue<string>();

    private static void Named(ProcessRun run, string told)
    {
        Assert.NotEqual(0, run.ExitCode);
        var error = Assert.Single(run.Output.Split('\n'), line => line.StartsWith(Error, StringComparison.Ordinal));
        Assert.Contains(told, error, StringComparison.Ordinal);
        if (told.StartsWith('«') || told.StartsWith('('))
        {
            Assert.Contains(Identity, error, StringComparison.Ordinal);
        }
    }

    private async Task NothingAsync()
    {
        Assert.Empty(repository.PullRequests());
        Assert.False(await repository.HoldsAsync(Branch));
    }

    /// <summary>One pull request is active, for this version, and cites the repository and the commit of its contract.</summary>
    private async Task OpenAsync(string version, string commit, string target = "refs/heads/main")
    {
        var open = Assert.Single(repository.PullRequests(), pull => pull["status"]!.GetValue<string>() == "active");
        Assert.Equal(("Régénérer le SDK pour acme-payments " + version, "refs/heads/" + Branch, target),
            (open["title"]!.GetValue<string>(), open["sourceRefName"]!.GetValue<string>(), open["targetRefName"]!.GetValue<string>()));
        Assert.Contains($"{AzureDevOpsServer.ContractRepository} @ {commit}", open["description"]!.GetValue<string>(), StringComparison.Ordinal);
        using var manifest = JsonDocument.Parse(await repository.TextAsync(Branch, ".foundry/manifest.json"));
        Assert.Equal(version, manifest.RootElement.GetProperty("contract").GetString());
    }
}
