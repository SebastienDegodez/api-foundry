using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>A seed is written in the configuration; a blank one is no seed (E1.7). Port of SeedTest.java.</summary>
public sealed class SeedTests
{
    [Fact]
    public void KeepsTheSeedAsWritten() => Assert.Equal("4211", new Seed("4211").Value);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ABlankSeedIsRefused(string? text) => Assert.Throws<ArgumentException>(() => new Seed(text!));
}
