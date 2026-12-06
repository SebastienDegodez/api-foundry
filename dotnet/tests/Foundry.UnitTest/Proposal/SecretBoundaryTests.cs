namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;

/// <summary>A secret glued to a non-ASCII letter is still found: the scanner errs on the side of finding it.</summary>
public sealed class SecretBoundaryTests
{
    [Fact]
    public void AnAccessKeyGluedToAnAccentedLetterIsFound() =>
        Assert.True(SecretKind.AwsAccessKey.IsIn(new ScannedText("a.yaml", "cléAKIAIOSFODNN7EXAMPLE")));

    [Fact]
    public void AClientSecretFollowedByANonAsciiLetterIsFound() =>
        Assert.True(SecretKind.ClientSecret.IsIn(new ScannedText("a.yaml", "client_secret=" + new string('a', 32) + "é")));

    [Fact]
    public void AnAccessKeyInsideALongerAsciiWordIsNotFound() =>
        Assert.False(SecretKind.AwsAccessKey.IsIn(new ScannedText("a.yaml", "xAKIAIOSFODNN7EXAMPLE")));
}
