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
[Trait("Category", "KiotaProof")]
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
    public async Task The_trigger_of_Foundry_opens_a_pull_request_that_touches_the_generated_code_alone()
    {
        await TheTeamChangesItsFilesAsync();
        await repository.ImportedAsync("2.4.0", Commit240, await SdkRegenerationRun.Contract240Async());

        var run = await repository.TriggeredAsync("2.4.0", Commit240);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.4.0", Commit240);
        var changed = await repository.ChangedAsync(SdkRegenerationRun.Branch);
        Assert.All(changed, path => Assert.True(path.StartsWith(SdkRegenerationRun.Generated + "/", StringComparison.Ordinal) || path is "contract/acme-payments.yaml" or ".foundry/manifest.json", path));
        Assert.Contains(SdkRegenerationRun.Generated + "/kiota-lock.json", changed);
        Assert.Contains("GetAsync", await repository.TextAsync(SdkRegenerationRun.Branch, SdkRegenerationRun.Generated + "/Payments/Item/Refunds/RefundsRequestBuilder.cs"), StringComparison.Ordinal);
        using var manifest = JsonDocument.Parse(await repository.TextAsync(SdkRegenerationRun.Branch, ".foundry/manifest.json"));
        Assert.Equal("2.4.0", manifest.RootElement.GetProperty("contract").GetString());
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
        await repository.PushedAsync(SdkRegenerationRun.Branch, "Adapter Custom", clone => File.WriteAllText(Path.Combine(clone, Extensions), "namespace AcmePayments.Client.Custom;\n"));
        await repository.ImportedAsync("2.5.0", Commit250, await SdkRegenerationRun.Contract250Async());

        var run = await repository.TriggeredAsync("2.5.0", Commit250);

        Assert.True(run.ExitCode == 0, run.Output);
        await OpenAsync("2.5.0", Commit250);
        Assert.Contains("namespace AcmePayments.Client.Custom;", await repository.TextAsync(SdkRegenerationRun.Branch, Extensions), StringComparison.Ordinal);
        Assert.Equal(3, await repository.CommitsAsync(SdkRegenerationRun.Branch));
        Assert.Equal(2, repository.Started().Count);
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
        Assert.Equal(["ci.yml " + SdkRegenerationRun.Branch], repository.Started());

        var build = await repository.CheckedAsync(SdkRegenerationRun.Branch, "build");

        Assert.NotEqual(0, build.ExitCode);
        Assert.Matches(@"Custom/RefundsExtensions\.cs\(\d+,\d+\): error CS1061", build.Output);
        Assert.DoesNotContain(await repository.ChangedAsync(SdkRegenerationRun.Branch), path => path.StartsWith(SdkRegenerationRun.Custom, StringComparison.Ordinal));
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
