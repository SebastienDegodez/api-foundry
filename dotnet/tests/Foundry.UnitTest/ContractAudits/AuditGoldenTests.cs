using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>
/// AC-03 of EP-010-S02: <c>foundry audit</c> on the reference contracts gives, in .NET, the very console report, SARIF
/// report and exit code the Java CLI gave, frozen in <c>docs/migration/golden/audit</c> by <c>scripts/migration/golden.sh</c>
/// (same arguments: <c>--contract contract.yaml --sarif name.sarif</c> in a working directory, the language forced).
/// </summary>
public sealed class AuditGoldenTests : IDisposable
{
    private readonly string work = Directory.CreateTempSubdirectory("foundry-audit-").FullName;

    [Theory]
    [InlineData("order-api-1.3", "reference/order-api-1.3-audit/order-api.yaml", "en")]
    [InlineData("payment-api-2.1", "reference/payment-api-2.1-audit/payment-api.yaml", "fr")]
    public void TheConsoleReportTheSarifReportAndTheExitCodeAreTheJavaOnes(string name, string contract, string language)
    {
        File.WriteAllText(Path.Combine(work, "contract.yaml"), Resources.Read(contract));
        var console = new StringWriter();

        var exit = new FileContractAudit(console, work).Run("contract.yaml", name + ".sarif", language == "fr" ? Language.French : Language.English);

        Assert.Equal(Resources.Read("golden/" + name + ".txt"), console + "exit code: " + exit + "\n");
        Assert.Equal(Resources.Read("golden/" + name + ".sarif"), File.ReadAllText(Path.Combine(work, name + ".sarif")));
    }

    public void Dispose() => Directory.Delete(work, recursive: true);
}
