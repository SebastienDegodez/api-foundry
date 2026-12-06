namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>Port of CorrectionTest.java.</summary>
public sealed class CorrectionTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void NamesThePathOfTheValueItReplaces(string? path) =>
        Assert.Throws<ArgumentException>(() => new Correction(path!, "0.10"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void WritesAValueRemovingOneIsNoCorrection(string? value) =>
        Assert.Throws<ArgumentException>(() => new Correction("request.body.price", value!));
}
