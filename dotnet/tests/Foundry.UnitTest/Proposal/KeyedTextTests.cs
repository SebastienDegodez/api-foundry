namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>Port of KeyedTextTest.java.</summary>
public sealed class KeyedTextTests
{
    [Fact]
    public void EachItemIsWrittenBesideItsKey() =>
        Assert.Equal("a:\n  - 1\n- 2\nb: [3, 4]\n# c:\n\na: 1\na: 2\nb: 3\nb: 4",
            new KeyedText("a:\n  - 1\n- 2\nb: [3, 4]\n# c:\n").WithItemsBesideTheirKeys());

    [Fact]
    public void ATextWithoutKeyOrItemIsKept()
    {
        Assert.Equal("name\nEclair\n", new KeyedText("name\nEclair").WithItemsBesideTheirKeys());
        Assert.Equal("b: []\n", new KeyedText("b: []").WithItemsBesideTheirKeys());
        Assert.Equal("- 1\n: 1", new KeyedText("- 1").WithItemsBesideTheirKeys());
    }
}
