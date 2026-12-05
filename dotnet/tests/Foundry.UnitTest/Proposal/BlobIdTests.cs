namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>Port of BlobIdTest.java.</summary>
public sealed class BlobIdTests
{
    [Fact]
    public void IsTheIdentityGitGivesTheText()
    {
        Assert.Equal(new BlobId("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391"), BlobId.Of(""));
        Assert.Equal(new BlobId("ce013625030ba8dba906f756967f9e9ca394464a"), BlobId.Of("hello\n"));
    }

    [Fact]
    public void CountsTheBytesOfTheText() =>
        Assert.Equal(new BlobId("c6003325155f475bd7c87731607525dce73be9cf"), BlobId.Of("é\n"));
}
