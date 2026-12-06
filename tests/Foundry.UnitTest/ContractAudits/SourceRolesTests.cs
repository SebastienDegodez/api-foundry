using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports SourceRolesTest.java: the part each source of an API plays in a team space (E1.9).</summary>
public sealed class SourceRolesTests
{
    [Fact]
    public void TheRepositoryIsPrimaryAndMicrocksSecondaryWhenTheApiIsInBoth()
    {
        Assert.Equal(
            ["secondary", "primary", "primary"],
            Roles(PrimarySource.Git, Audited(SourceKind.Microcks, "Order API", "1.3"), Audited(SourceKind.Git, "Order API", "1.3"), Audited(SourceKind.Microcks, "Payment API", "2.1")));
    }

    [Fact]
    public void AVersionOnlyOneSourceHoldsIsItsOwnPrimarySource()
    {
        Assert.Equal(
            ["primary", "no-microcks-copy"],
            Roles(PrimarySource.Git, Audited(SourceKind.Microcks, "Order API", "1.3"), Audited(SourceKind.Git, "Order API", "1.4")));
        Assert.Equal(
            ["primary", "no-microcks-copy"],
            Roles(PrimarySource.Microcks, Audited(SourceKind.Microcks, "Order API", "1.3"), Audited(SourceKind.Git, "Order API", "2.0")));
    }

    [Fact]
    public void ARepositoryContractWithoutCopyInMicrocksSaysSoAndAFilePlaysNoPart()
    {
        Assert.Equal(
            ["no-microcks-copy", string.Empty, "primary"],
            Roles(PrimarySource.Git, Audited(SourceKind.Git, "Claims API", "0.9"), Audited(SourceKind.File, "Payment API", "2.1"), Audited(SourceKind.Microcks, "Payment API", "2.1")));
    }

    [Fact]
    public void MicrocksDesignatedPrimaryMakesTheRepositoryCopySecondary()
    {
        Assert.Equal(
            ["primary", "secondary", "no-microcks-copy"],
            Roles(PrimarySource.Microcks, Audited(SourceKind.Microcks, "Order API", "1.3"), Audited(SourceKind.Git, "Order API", "1.3"), Audited(SourceKind.Git, "Claims API", "0.9")));
    }

    private static List<string> Roles(PrimarySource primary, params ContractAudited[] audits) =>
        [.. AuditOverviewViewModel.Of(audits, [], [], new HashSet<ApiIdentity>(), primary).Contracts.Select(summary => summary.Role)];

    private static ContractAudited Audited(SourceKind source, string name, string version)
    {
        var outline = ContractFixtures.Empty(name, version);
        var audit = new AuditContractUseCase(new Outlined(outline), Ruleset.Foundry()).Audit(new ContractOrigin(source, name + "-" + version + ".yaml"), "contract");
        return new ContractAudited(audit, DateTimeOffset.UnixEpoch);
    }

    private sealed class Outlined(ContractOutline outline) : IContractOutlines
    {
        public ContractOutline Outline(string content) => outline;
    }
}
