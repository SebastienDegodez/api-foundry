namespace Foundry.IntegrationTest.Cli;

public sealed class AuditTest : IDisposable
{
    private const string Contract = "openapi: 3.0.3\ninfo: {title: Mini API, version: '1'}\npaths:\n  /items:\n    get:\n      responses:\n        '200': {description: ok}\n";

    private readonly string work = Directory.CreateTempSubdirectory("foundry-cli-audit-").FullName;

    [Fact]
    public void Audits_a_contract_file_and_writes_the_sarif_report()
    {
        File.WriteAllText(Path.Combine(work, "mini.yaml"), Contract);
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = global::Foundry.Cli.AuditCommand.Run(["--contract", "mini.yaml", "--sarif", "mini.sarif", "--language", "en"], output, error, work);

        Assert.Equal(2, code);
        Assert.StartsWith("Mini API 1, ruleset foundry v1\n", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("1 findings: 1 errors, 0 warnings", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("\"uri\" : \"mini.yaml\"", File.ReadAllText(Path.Combine(work, "mini.sarif")), StringComparison.Ordinal);
    }

    [Fact]
    public void Refuses_a_file_that_is_not_an_openapi_contract()
    {
        File.WriteAllText(Path.Combine(work, "not.yaml"), "[a, b]\n");
        using var output = new StringWriter();
        using var error = new StringWriter();

        var code = global::Foundry.Cli.AuditCommand.Run(["--contract", "not.yaml"], output, error, work);

        Assert.Equal(2, code);
        Assert.Contains("NotOpenApi", error.ToString(), StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(work, recursive: true);
}
