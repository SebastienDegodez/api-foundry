using Foundry.Infrastructure.ContractAudits;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports ArtifactLocationTest.java: where the SARIF report locates the file the command line audits (E1.19).</summary>
public sealed class ArtifactLocationTests
{
    private const string Workspace = "/builds/payments/order-api";

    [Fact]
    public void ARelativePathStaysRelativeWithForwardSlashes()
    {
        Assert.Equal("contracts/order-api.yaml", ArtifactLocation.Of("contracts\\order-api.yaml", Workspace));
        Assert.Equal("contracts/order-api.yaml", ArtifactLocation.Of("./contracts/order-api.yaml", Workspace));
    }

    [Fact]
    public void AnAbsolutePathUnderTheWorkingDirectoryBecomesRelative()
    {
        Assert.Equal("contracts/order-api.yaml", ArtifactLocation.Of("/builds/payments/order-api/contracts/order-api.yaml", Workspace));
    }

    [Fact]
    public void AnAbsolutePathOutsideTheWorkingDirectoryIsAFileUri()
    {
        Assert.Equal("file:///tmp/order%20api.yaml", ArtifactLocation.Of("/tmp/order api.yaml", Workspace));
        Assert.Equal("file:///builds/shared/order-api.yaml", ArtifactLocation.Of("../../shared/order-api.yaml", Workspace));
    }

    [Fact]
    public void AWindowsPathWithADriveIsAFileUri()
    {
        Assert.Equal("file:///C:/work/order%20api.yaml", ArtifactLocation.Of("C:\\work\\order api.yaml", Workspace));
    }
}
