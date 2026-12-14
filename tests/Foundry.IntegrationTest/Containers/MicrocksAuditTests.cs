using System.Text.Json;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// <c>foundry audit --contract microcks:&lt;API name&gt;:&lt;version&gt;</c> (E1.1, E1.9) against the real Microcks of the run:
/// the contract of an API Microcks already imported is audited with the rules of a file, the SARIF report names the file
/// Microcks gives it, and an API Microcks does not hold, or a Microcks that does not answer, ends with exit code 1. The
/// Keycloak that protects a Microcks is proven by <see cref="MicrocksServiceAccountTests"/>: here the command line reads the
/// protected Microcks with its service account too.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksAuditTests(SharedInfrastructure infrastructure) : IDisposable, IClassFixture<StartedContainers>
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-audit-microcks-").FullName;

    [Fact]
    public async Task The_contract_of_an_imported_API_is_audited_like_a_file_and_the_SARIF_names_its_Microcks_file()
    {
        Import();
        var sarif = Path.Combine(directory, "microcks.sarif");

        var run = await CliRun.Of("audit", "--contract", "microcks:Audit Command API:1.0", "--microcks-url", infrastructure.Microcks.GetHttpEndpoint().ToString(), "--sarif", sarif);

        // A contract that declares no 4xx response has an error finding: exit code 2.
        Assert.True(run.ExitCode == 2, run.Described);
        Assert.StartsWith("Audit Command API 1.0, ruleset foundry v1\n", run.Output, StringComparison.Ordinal);
        Assert.Contains("error audit.error-responses v1 GET /audit-command-api:", run.Output, StringComparison.Ordinal);
        var results = JsonDocument.Parse(File.ReadAllText(sarif)).RootElement.GetProperty("runs")[0].GetProperty("results");
        Assert.Equal(
            "Audit%20Command%20API-1.0.yaml",
            results[0].GetProperty("locations")[0].GetProperty("physicalLocation").GetProperty("artifactLocation").GetProperty("uri").GetString());
    }

    [Fact]
    public async Task The_address_of_Microcks_comes_from_the_environment_when_the_option_is_not_given()
    {
        Import();
        var variables = new Dictionary<string, string> { ["LANG"] = "en_US.UTF-8", ["FOUNDRY_MICROCKS_URL"] = infrastructure.Microcks.GetHttpEndpoint().ToString() };

        var run = await CliRun.In(variables, "audit", "--contract", "microcks:Audit Command API:1.0");

        Assert.True(run.ExitCode == 2, run.Described);
        Assert.StartsWith("Audit Command API 1.0, ruleset foundry v1\n", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_API_Microcks_does_not_hold_ends_with_exit_code_one_in_the_language_asked()
    {
        var url = infrastructure.Microcks.GetHttpEndpoint().ToString();

        var english = await CliRun.Of("audit", "--contract", "microcks:No Such API:9.9", "--microcks-url", url);
        var french = await CliRun.In(CliRun.French, "audit", "--contract", "microcks:No Such API:9.9", "--microcks-url", url);

        Assert.Equal(1, english.ExitCode);
        Assert.Equal("no API No Such API 9.9 imported in Microcks\n", english.Errors);
        Assert.Equal(1, french.ExitCode);
        Assert.Equal("aucune API No Such API 9.9 importée dans Microcks\n", french.Errors);
        Assert.Equal(string.Empty, english.Output);
    }

    [Fact]
    public async Task A_protected_Microcks_is_read_with_the_service_account_given_by_options_and_refuses_the_command_line_without_it()
    {
        var token = TestContext.Current.CancellationToken;
        var url = (await infrastructure.ProtectedMicrocksAsync(token)).GetHttpEndpoint().ToString();
        var tokenUrl = new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/microcks/protocol/openid-connect/token").ToString();
        var secret = Path.Combine(directory, "secret");
        await File.WriteAllTextAsync(secret, "foundry-reader-secret\n", token);
        var wrong = Path.Combine(directory, "wrong");
        await File.WriteAllTextAsync(wrong, "not-the-secret\n", token);

        var anonymous = await CliRun.Of("audit", "--contract", "microcks:Order API:1.3", "--microcks-url", url);
        var authorised = await CliRun.Of("audit", "--contract", "microcks:Order API:1.3", "--microcks-url", url, "--microcks-token-url", tokenUrl, "--microcks-client-secret-file", secret);
        var mistaken = await CliRun.Of("audit", "--contract", "microcks:Order API:1.3", "--microcks-url", url, "--microcks-token-url", tokenUrl, "--microcks-client-secret-file", wrong);

        // Microcks refuses a read without a token; with the account it answers, and holds no such API.
        Assert.Equal("Microcks unavailable\n", anonymous.Errors);
        Assert.Equal("no API Order API 1.3 imported in Microcks\n", authorised.Errors);
        Assert.Equal("Microcks unavailable\n", mistaken.Errors);
        Assert.All(new[] { anonymous, authorised, mistaken }, run => Assert.Equal(1, run.ExitCode));
    }

    /// <summary>A one-operation contract of an API of its own (no other Microcks test reads it), in a file named after it: Microcks names the contract after that file.</summary>
    private void Import()
    {
        var path = Path.Combine(directory, "audit-command-api-1.0.yaml");
        File.WriteAllText(path, "openapi: 3.0.3\ninfo:\n  title: Audit Command API\n  version: \"1.0\"\npaths:\n  /audit-command-api:\n    get:\n      responses:\n        '200':\n          description: OK\n");
        infrastructure.Microcks.ImportAsMainArtifact(path);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);
}
