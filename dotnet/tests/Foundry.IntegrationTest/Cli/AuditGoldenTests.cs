using System.Text;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The console report, the SARIF report and the exit code of <c>foundry audit</c> on the reference contracts are, byte for
/// byte, the ones the Java command line gave, frozen in <c>docs/migration/golden/audit</c> by <c>scripts/migration/golden.sh</c>
/// (same arguments: <c>--contract contract.yaml --sarif name.sarif</c> in a working directory, the language forced). The
/// run is the real entry point of the command line, not the audit use case.
/// </summary>
public sealed class AuditGoldenTests : IDisposable
{
    private readonly string work = Directory.CreateTempSubdirectory("foundry-audit-golden-").FullName;

    [Theory]
    [InlineData("order-api-1.3", "reference/order-api-1.3-audit/order-api.yaml", "en")]
    [InlineData("payment-api-2.1", "reference/payment-api-2.1-audit/payment-api.yaml", "fr")]
    public void The_console_report_the_SARIF_report_and_the_exit_code_are_the_Java_ones(string name, string contract, string language)
    {
        File.WriteAllText(Path.Combine(work, "contract.yaml"), Golden(contract));
        var variables = language == "fr" ? CliRun.French : CliRun.English;

        var run = CliRun.In(work, variables, "audit", "--contract", "contract.yaml", "--sarif", name + ".sarif");

        Assert.Equal(File.ReadAllBytes(Path.Combine(CliRun.Workspace, "golden", name + ".txt")), Encoding.UTF8.GetBytes(run.Output + "exit code: " + run.ExitCode + "\n"));
        Assert.Equal(File.ReadAllBytes(Path.Combine(CliRun.Workspace, "golden", name + ".sarif")), File.ReadAllBytes(Path.Combine(work, name + ".sarif")));
    }

    private static string Golden(string relative) => File.ReadAllText(Path.Combine(CliRun.Workspace, relative));

    public void Dispose() => Directory.Delete(work, recursive: true);
}
