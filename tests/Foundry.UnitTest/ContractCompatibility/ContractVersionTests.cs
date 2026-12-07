using Foundry.Domain.Contract;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>The version a change calls for keeps the contract's numbering (E1.14): 1.3.0 → 2.0.0 for a breaking change, 1.4.0 for a compatible one.</summary>
public sealed class ContractVersionTests
{
    [Theory]
    [InlineData("1.3", VersionBump.Patch, "1.3.1")]
    [InlineData("1", VersionBump.Minor, "1.1")]
    [InlineData("1", VersionBump.Patch, "1.0.1")]
    [InlineData("123456788", VersionBump.Major, "123456789")]
    public void The_next_version_keeps_the_numbering(string current, VersionBump bump, string next) =>
        Assert.Equal(new ContractVersion(next), new ContractVersion(current).Next(bump));

    [Theory]
    [InlineData("1.3.0-beta")]
    [InlineData("1..3")]
    public void A_version_that_is_not_numbered_has_no_next_version(string current) =>
        Assert.Null(new ContractVersion(current).Next(VersionBump.Major));
}
