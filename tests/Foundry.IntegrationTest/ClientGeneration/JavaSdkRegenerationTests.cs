using Foundry.Domain.ClientGeneration;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The regeneration of a Java SDK repository by its own CI (P4.10), as <see cref="SdkRegenerationTests"/> proves it in .NET, whose workflow is the same: the
/// trigger of Foundry, or the schedule when it was lost, opens one pull request with the code, the contract, the manifest, the version of <c>pom.xml</c> and
/// its entry of the changelog, nothing of the team's touched. Run with the proof of Kiota (trait <c>Category=KiotaProof</c>).
/// </summary>
[Trait("Category", "KiotaProof"), Trait("Proves", "java")]
public sealed class JavaSdkRegenerationTests : IAsyncLifetime
{
    private const string Branch = "foundry/regenerate-sdk-java";
    private const string Commit = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Custom = "src/main/java/acmepayments/client/custom/Refunds.java";

    private SdkRegenerationRun repository = null!;

    public async ValueTask InitializeAsync() => repository = await SdkRegenerationRun.InitialisedAsync(ClientLanguage.Java);

    public ValueTask DisposeAsync() => repository.DisposeAsync();

    // AC-04
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task One_pull_request_brings_the_code_the_version_and_its_entry_and_leaves_the_code_of_the_team(bool triggered)
    {
        await repository.PushedAsync("main", "Ma classe", clone =>
        {
            File.WriteAllText(Path.Combine(clone, Custom), "package acmepayments.client.custom;\n\nfinal class Refunds {\n}\n");
            File.WriteAllText(Path.Combine(clone, "pom.xml"), File.ReadAllText(Path.Combine(clone, "pom.xml")).Replace("<groupId>acmepayments</groupId>", "<groupId>com.acme</groupId>", StringComparison.Ordinal));
        });
        await repository.ImportedAsync("2.4.0", Commit, await SdkRepositoryRuns.Contract240Async());

        var run = triggered ? await repository.TriggeredAsync("2.4.0", Commit) : await repository.ScheduledAsync();

        Assert.True(run.ExitCode == 0, run.Output);
        var opened = Assert.Single(repository.PullRequests());
        Assert.Equal(("Régénérer le SDK pour acme-payments 2.4.0", Branch), (opened["title"]!.GetValue<string>(), opened["head"]!.GetValue<string>()));
        var changed = await repository.ChangedAsync(Branch);
        Assert.All(changed, path => Assert.True(repository.Project.IsGenerated(path) || path is "contract/acme-payments.yaml" or ".foundry/manifest.json" or "pom.xml" or "CHANGELOG.md", path));
        Assert.Contains("get(", await repository.TextAsync(Branch, repository.Project.Generated + "/payments/item/refunds/RefundsRequestBuilder.java"), StringComparison.Ordinal);
        var project = await repository.TextAsync(Branch, "pom.xml");
        Assert.Contains("\n  <version>1.1.0</version>\n", project, StringComparison.Ordinal);
        Assert.Contains("\n  <groupId>com.acme</groupId>\n", project, StringComparison.Ordinal);
        Assert.StartsWith("# Changelog\n\n## 1.1.0\n\nContrat `acme-payments` `2.4.0`.\n\n### Compatible\n\n- Ajouté : `refunds.list`\n", await repository.TextAsync(Branch, "CHANGELOG.md"), StringComparison.Ordinal);
        Assert.Equal(["ci.yml " + Branch], repository.Started());

        // The next check opens no second one, and that of the generated code accepts what Foundry regenerated.
        Assert.Equal(0, (await repository.ScheduledAsync()).ExitCode);
        Assert.Single(repository.PullRequests());
        var check = await repository.CheckedAsync(Branch, "generated-code");
        Assert.True(check.ExitCode == 0, check.Output);
    }

    [Fact]
    public async Task A_contract_whose_descriptions_alone_changed_raises_the_patch()
    {
        var described = (await SdkRepositoryRuns.Contract230Async()).Replace("version: \"2.3.0\"", "version: \"2.3.1\"", StringComparison.Ordinal)
            .Replace("description: The refund\n", "description: The refund, once accepted\n", StringComparison.Ordinal);
        await repository.ImportedAsync("2.3.1", Commit, described);

        var run = await repository.TriggeredAsync("2.3.1", Commit);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.StartsWith("# Changelog\n\n## 1.0.1\n\nContrat `acme-payments` `2.3.1`.\n\n- Documentation du contrat mise à jour\n", await repository.TextAsync(Branch, "CHANGELOG.md"), StringComparison.Ordinal);
    }
}
