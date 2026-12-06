namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

/// <summary>Where .NET regex and URI semantics differ from Java 21's, the ported code keeps Java's.</summary>
public sealed class JavaRegexParityTests
{
    [Fact]
    public void AValueListPrintsAsAJavaList() => Assert.Equal("[a, b]", new ValueList<string>(["a", "b"]).ToString());

    [Fact]
    public void ACheckResultPrintsAsAJavaRecord() =>
        Assert.Equal("CheckResult[check=" + DeliveryCheck.OpenapiValid + ", findings=[]]",
            CheckResult.Passed(DeliveryCheck.OpenapiValid).ToString());

    [Fact]
    public void AHandleComparesItsAddressByTextAsJavaUriDoes()
    {
        PullRequestPin pin = new("42", new MergeCommit("8d2f3b6"));
        Assert.NotEqual(new PullRequestHandle(new Uri("https://forge.test/pr/42"), pin),
            new PullRequestHandle(new Uri("https://forge.test/pr/42#top"), pin));
        Assert.Equal(new PullRequestHandle(new Uri("https://forge.test/pr/42"), pin),
            new PullRequestHandle(new Uri("https://forge.test/pr/42"), pin));
    }
}
