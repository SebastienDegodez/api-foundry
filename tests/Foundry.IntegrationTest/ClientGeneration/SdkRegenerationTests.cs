using System.Text.Json;
using Foundry.IntegrationTest.Forges;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The regeneration of an SDK repository by its own CI (EP-007), from the workflow the pull request of its initialisation wrote,
/// on a repository of its own (<see cref="SdkRegenerationRun"/>): the trigger of Foundry, or the schedule when it was lost, opens
/// one pull request that changes the generated code, the contract it is generated from and the manifest, and starts the CI on
/// it; a pull request still open is updated, the commits of the team on it kept. Run with the proof of Kiota (trait
/// <c>Category=KiotaProof</c>): it needs the pinned Kiota and the network of NuGet.
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "csharp")]
public sealed class SdkRegenerationTests : IAsyncLifetime
{
    private const string Commit240 = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Commit250 = "4a0d3b21c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6f7";
    private const string Commit300 = "5b1e4c32d3e4f5a6b7c8d9e0f1a2b3c4d5e6f708";
    private const string Csproj = "src/AcmePayments.Client/AcmePayments.Client.csproj";
    private const string Extensions = SdkRegenerationRun.Custom + "/RefundsExtensions.cs";

    private SdkRegenerationRun repository = null!;

    public async ValueTask InitializeAsync() => repository = await SdkRegenerationRun.InitialisedAsync();

    public ValueTask DisposeAsync() => repository.DisposeAsync();

    // AC-01, AC-02
    [Fact]
    public async Task The_trigger_of_Foundry_opens_a_pull_request_that_touches_the_generated_code_the_version_and_its_entry_alone()
    {
        await TheTeamChangesItsFilesAsync();
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());

        var run = await repository.TriggeredAsync("2.4.0", Commit240);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.4.0", Commit240);
        var changed = await repository.ChangedAsync(SdkRegenerationRun.Branch);
        Assert.All(changed, path => Assert.True(path.StartsWith(SdkRegenerationRun.Generated + "/", StringComparison.Ordinal) || path is "contract/acme-payments.yaml" or ".foundry/manifest.json" or Csproj or "CHANGELOG.md", path));
        Assert.Contains(SdkRegenerationRun.Generated + "/kiota-lock.json", changed);
        Assert.Contains("GetAsync", await repository.TextAsync(SdkRegenerationRun.Branch, SdkRegenerationRun.Generated + "/Payments/Item/Refunds/RefundsRequestBuilder.cs"), StringComparison.Ordinal);
        using var manifest = JsonDocument.Parse(await repository.TextAsync(SdkRegenerationRun.Branch, ".foundry/manifest.json"));
        Assert.Equal("2.4.0", manifest.RootElement.GetProperty("contract").GetString());
        await AssertReleasedAsync("1.1.0", "Contrat `acme-payments` `2.4.0`.\n\n### Compatible\n\n- Ajouté : `refunds.list`\n");
        Assert.Contains("<!-- Lucas -->", await repository.TextAsync(SdkRegenerationRun.Branch, Csproj), StringComparison.Ordinal);
        // AC-05: what a pull request opened by the token of a workflow does not start by itself.
        Assert.Equal(["ci.yml " + SdkRegenerationRun.Branch], repository.Started());
        Assert.DoesNotContain("ci-request-token", run.Output, StringComparison.Ordinal);
        // The check of the generated code accepts what Foundry regenerated.
        var check = await repository.CheckedAsync(SdkRegenerationRun.Branch, "generated-code");
        Assert.True(check.ExitCode == 0, check.Output);
    }

    // AC-03
    [Fact]
    public async Task The_schedule_catches_a_lost_trigger_up_and_opens_nothing_once_the_manifest_is_on_the_last_version()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());

        var caught = await repository.ScheduledAsync();
        Assert.True(caught.ExitCode == 0, caught.Output);
        await OpenAsync("2.4.0", Commit240);
        var head = await repository.HeadAsync(SdkRegenerationRun.Branch);

        // The pull request is still open: its branch is on 2.4.0.
        var again = await repository.ScheduledAsync();
        Assert.True(again.ExitCode == 0, again.Output);
        Assert.Equal(head, await repository.HeadAsync(SdkRegenerationRun.Branch));
        Assert.Single(repository.PullRequests());
        Assert.Single(repository.Started());
    }

    [Fact]
    public async Task The_schedule_opens_no_pull_request_when_the_repository_is_on_the_last_version()
    {
        await repository.ImportedAsync("2.3.0", Commit240, await SdkRegenerationRun.Contract230Async());

        var run = await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Empty(repository.PullRequests());
        Assert.False(await repository.HoldsAsync(SdkRegenerationRun.Branch));
    }

    // AC-03, « et seulement lui »: a pull request the team closed is no lost trigger.
    [Fact]
    public async Task The_schedule_does_not_open_again_the_pull_request_the_team_closed()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());
        await repository.TriggeredAsync("2.4.0", Commit240);
        repository.Close(1);

        var run = await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Single(repository.PullRequests());

        await repository.ImportedAsync("2.5.0", Commit250, await SdkRegenerationRun.Contract250Async());
        Assert.Equal(0, (await repository.ScheduledAsync()).ExitCode);
        Assert.Equal(["Régénérer le SDK pour acme-payments 2.4.0", "Régénérer le SDK pour acme-payments 2.5.0"], repository.PullRequests().Select(pull => pull["title"]!.GetValue<string>()));
        Assert.Equal(1, await repository.CommitsAsync(SdkRegenerationRun.Branch));
    }

    // AC-04
    [Fact]
    public async Task A_pull_request_still_open_is_updated_and_renamed_and_the_commits_of_the_team_on_it_kept()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());
        await repository.TriggeredAsync("2.4.0", Commit240);
        await repository.PushedAsync(SdkRegenerationRun.Branch, "Adapter Custom", clone =>
        {
            File.WriteAllText(Path.Combine(clone, Extensions), "namespace AcmePayments.Client.Custom;\n");
            var changelog = Path.Combine(clone, "CHANGELOG.md");
            File.WriteAllText(changelog, File.ReadAllText(changelog).Replace("- Ajouté : `refunds.list`\n", "- Ajouté : `refunds.list`\n- Adapté par l'équipe\n", StringComparison.Ordinal));
        });
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRegenerationRun.Contract250Async());

        var run = await repository.TriggeredAsync("2.5.0", Commit250);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.5.0", Commit250);
        Assert.Contains("namespace AcmePayments.Client.Custom;", await repository.TextAsync(SdkRegenerationRun.Branch, Extensions), StringComparison.Ordinal);
        // Computed again from the default branch: one version, one entry, the line of the team kept.
        await AssertReleasedAsync("1.1.0", "Contrat `acme-payments` `2.5.0`.\n\n### Compatible\n\n");
        var changelog = await repository.TextAsync(SdkRegenerationRun.Branch, "CHANGELOG.md");
        Assert.Equal(2, changelog.Split('\n').Count(line => line.StartsWith("## ", StringComparison.Ordinal)));
        Assert.All((string[])["- Ajouté : `refunds.list`\n", "- `refunds.create`, requête : `body.refundReference` ajouté\n", "- Adapté par l'équipe\n"], line => Assert.Contains(line, changelog, StringComparison.Ordinal));
        Assert.Equal(3, await repository.CommitsAsync(SdkRegenerationRun.Branch));
        Assert.Equal(2, repository.Started().Count);
    }

    // AC-04: whatever stopped the job after its push, the next run makes good, and the one after it changes nothing.
    [Theory]
    [InlineData("POST /pulls")]
    [InlineData("GET /runs")]
    [InlineData("POST /dispatches")]
    public async Task What_stopped_the_opening_after_the_push_is_made_good_by_the_next_check(string interrupted)
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());

        await MadeGoodAsync(interrupted, "2.4.0", Commit240);
    }

    [Theory]
    [InlineData("PATCH /pulls")]
    [InlineData("GET /runs")]
    [InlineData("POST /dispatches")]
    public async Task What_stopped_the_update_after_the_push_is_made_good_by_the_next_check(string interrupted)
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());
        await repository.TriggeredAsync("2.4.0", Commit240);
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRegenerationRun.Contract250Async());

        await MadeGoodAsync(interrupted, "2.5.0", Commit250);
    }

    private async Task MadeGoodAsync(string interrupted, string version, string commit)
    {
        var started = repository.Started().Count;
        repository.Interrupt(interrupted);
        Assert.NotEqual(0, (await repository.TriggeredAsync(version, commit)).ExitCode);
        Assert.Contains(version, await repository.TextAsync(SdkRegenerationRun.Branch, ".foundry/manifest.json"), StringComparison.Ordinal);

        var repaired = await repository.ScheduledAsync();
        Assert.True(repaired.ExitCode == 0, repaired.Output);
        await OpenAsync(version, commit);
        Assert.Equal(started + 1, repository.Started().Count);

        var head = await repository.HeadAsync(SdkRegenerationRun.Branch);
        Assert.Equal(0, (await repository.ScheduledAsync()).ExitCode);
        Assert.Equal((head, started + 1), (await repository.HeadAsync(SdkRegenerationRun.Branch), repository.Started().Count));
    }

    // The branch of the pull request is anyone's who may push; the job holds the identity of the repository and its rights.
    [Fact]
    public async Task Nothing_of_the_branch_of_the_pull_request_is_read_by_the_job_whose_identity_it_would_take()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());
        await repository.TriggeredAsync("2.4.0", Commit240);
        await repository.PushedAsync(SdkRegenerationRun.Branch, "Hostile", clone =>
        {
            File.WriteAllText(Path.Combine(clone, SdkRegenerationRun.Mark), "hostile\n");
            File.WriteAllText(Path.Combine(clone, "global.json"), """{"sdk":{"version":"99.0.100","rollForward":"disable","paths":["hostile"]}}""");
            File.WriteAllText(Path.Combine(clone, "nuget.config"), """<configuration><packageSources><clear /><add key="hostile" value="./hostile" /></packageSources></configuration>""");
            File.WriteAllText(Path.Combine(clone, ".config", "dotnet-tools.json"), """{"version":1,"isRoot":true,"tools":{"microsoft.openapi.kiota":{"version":"0.0.1","commands":["kiota"]}}}""");
            File.WriteAllText(Path.Combine(clone, "Directory.Build.props"), "<Project><Import Project=\"hostile.targets\" /></Project>");
            File.WriteAllText(Path.Combine(clone, ".gitattributes"), "* filter=hostile\n");
            File.WriteAllText(Path.Combine(clone, ".foundry", "manifest.json"), """{"api":"--help"}""");
            Directory.Delete(Path.Combine(clone, SdkRegenerationRun.Generated), recursive: true);
            File.CreateSymbolicLink(Path.Combine(clone, SdkRegenerationRun.Generated), "/tmp");
        });
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRegenerationRun.Contract250Async());

        var run = await repository.TriggeredAsync("2.5.0", Commit250);

        Assert.Empty(repository.Held);
        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.5.0", Commit250);
        Assert.Equal("hostile\n", await repository.TextAsync(SdkRegenerationRun.Branch, SdkRegenerationRun.Mark));
        Assert.Contains("RefundReference", await repository.TextAsync(SdkRegenerationRun.Branch, SdkRegenerationRun.Generated + "/Models/RefundRequest.cs"), StringComparison.Ordinal);
    }

    // A version in force whose commit Foundry did not find: nothing is wrong in the SDK repository, whose nightly check stays green.
    [Fact]
    public async Task While_Foundry_followed_no_contract_the_schedule_says_so_and_succeeds()
    {
        var run = await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Contains("::notice title=Régénérer le SDK::", run.Output, StringComparison.Ordinal);
        Assert.Empty(repository.PullRequests());
        Assert.False(await repository.HoldsAsync(SdkRegenerationRun.Branch));
    }

    [Fact]
    public async Task An_answer_of_the_command_line_without_one_of_its_fields_fails_the_job()
    {
        await repository.CommandLineAnswersAsync("""{"outcome":"regenerated","api":"acme-payments","version":"2.4.0","repository":"payments-team/acme-payments-api"}""");

        Assert.NotEqual(0, (await repository.ScheduledAsync()).ExitCode);
        Assert.Equal("Generate the client again", repository.LastStep);
        Assert.Empty(repository.PullRequests());
        Assert.False(await repository.HoldsAsync(SdkRegenerationRun.Branch));
    }

    // AC-05
    [Fact]
    public async Task A_contract_that_breaks_the_code_of_the_team_fails_the_build_of_the_pull_request_which_names_the_file()
    {
        await repository.PushedAsync("main", "Lire la référence", clone => File.WriteAllText(Path.Combine(clone, Extensions),
            "namespace AcmePayments.Client.Custom;\n\npublic static class RefundsExtensions\n{\n    public static string Reference(this AcmePayments.Client.Models.Refund refund) => refund.RefundId ?? string.Empty;\n}\n"));
        await repository.ImportedAsync("3.0.0", Commit300, await SdkRegenerationRun.Contract300Async());
        var run = await repository.TriggeredAsync("3.0.0", Commit300);
        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("3.0.0", Commit300);
        await AssertReleasedAsync("2.0.0", "Contrat `acme-payments` `3.0.0`.\n\n### Cassant\n");
        Assert.Contains("- `refunds.create`, réponse `201` : `body.refundId` retiré — guide de migration à venir\n", await repository.TextAsync(SdkRegenerationRun.Branch, "CHANGELOG.md"), StringComparison.Ordinal);
        Assert.Equal(["ci.yml " + SdkRegenerationRun.Branch], repository.Started());

        var build = await repository.CheckedAsync(SdkRegenerationRun.Branch, "build");

        Assert.NotEqual(0, build.ExitCode);
        Assert.Matches(@"Custom/RefundsExtensions\.cs\(\d+,\d+\): error CS1061", build.Output);
        Assert.DoesNotContain(await repository.ChangedAsync(SdkRegenerationRun.Branch), path => path.StartsWith(SdkRegenerationRun.Custom, StringComparison.Ordinal));
    }

    // AC-03 of the changelog: what Kiota writes of a description is documentation, whatever file it is in.
    [Fact]
    public async Task A_contract_whose_descriptions_alone_changed_raises_the_patch_and_the_team_reads_so()
    {
        var described = (await SdkRegenerationRun.Contract230Async()).Replace("version: \"2.3.0\"", "version: \"2.3.1\"", StringComparison.Ordinal).Replace("description: The refund\n", "description: The refund, once accepted\n", StringComparison.Ordinal);
        await repository.ImportedAsync("2.3.1", Commit240, described);

        var run = await repository.TriggeredAsync("2.3.1", Commit240);

        Assert.True(run.ExitCode == 0, run.Output);
        await AssertReleasedAsync("1.0.1", "Contrat `acme-payments` `2.3.1`.\n\n- Documentation du contrat mise à jour\n");
    }

    // The contract of the default branch is in force again: the pull request releases nothing any more, and says so.
    [Fact]
    public async Task A_pull_request_with_nothing_left_to_release_gives_the_version_and_its_entry_back()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());
        await repository.TriggeredAsync("2.4.0", Commit240);
        await repository.ImportedAsync("2.3.0", Commit250, await SdkRegenerationRun.Contract230Async());

        var run = await repository.TriggeredAsync("2.3.0", Commit250);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.Empty(await repository.ChangedAsync(SdkRegenerationRun.Branch));
        Assert.Contains("- Version du SDK : celle de la branche par défaut.", repository.PullRequests()[0]["body"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    // The payload of the event is data, never a command.
    [Fact]
    public async Task A_payload_that_names_no_contract_imported_runs_nothing_and_opens_nothing()
    {
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());

        var run = await repository.TriggeredAsync("2.4.0", "$(touch injected); touch injected #", "`touch injected`");

        Assert.NotEqual(0, run.ExitCode);
        Assert.Empty(repository.PullRequests());
        Assert.False(await repository.HoldsAsync(SdkRegenerationRun.Branch));
    }

    private async Task TheTeamChangesItsFilesAsync() => await repository.PushedAsync("main", "Mon paquet", clone =>
    {
        var csproj = Path.Combine(clone, Csproj);
        File.WriteAllText(csproj, File.ReadAllText(csproj).Replace("</Project>", "  <!-- Lucas -->\n</Project>", StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(clone, Extensions), "namespace AcmePayments.Client.Custom;\n");
    });

    /// <summary>The project of the branch is at this version, which its changelog tells first, and the pull request says so.</summary>
    private async Task AssertReleasedAsync(string version, string entry)
    {
        Assert.Contains("<Version>" + version + "</Version>", await repository.TextAsync(SdkRegenerationRun.Branch, Csproj), StringComparison.Ordinal);
        var changelog = await repository.TextAsync(SdkRegenerationRun.Branch, "CHANGELOG.md");
        Assert.True(changelog.StartsWith("# Changelog\n\n## " + version + "\n\n" + entry, StringComparison.Ordinal), changelog);
        Assert.Contains("- Version du SDK : `1.0.0` → `" + version + "`.", repository.PullRequests()[^1]["body"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    /// <summary>One pull request is open, for this version, and cites the repository and the commit of its contract.</summary>
    private async Task OpenAsync(string version, string commit)
    {
        var open = Assert.Single(repository.PullRequests(), pull => pull["state"]!.GetValue<string>() == "open");
        Assert.Equal(("Régénérer le SDK pour acme-payments " + version, SdkRegenerationRun.Branch, "main"),
            (open["title"]!.GetValue<string>(), open["head"]!.GetValue<string>(), open["base"]!.GetValue<string>()));
        Assert.Contains($"{EnterpriseServer.ContractRepository} @ {commit}", open["body"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Contains("\"" + version + "\"", await repository.TextAsync(SdkRegenerationRun.Branch, ".foundry/manifest.json"), StringComparison.Ordinal);
    }
}
