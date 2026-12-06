using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>The files of a repository that hold its contracts (E5.6). Port of ContractFilePatternTest.java.</summary>
public sealed class ContractFilePatternTests
{
    private const int MaximumLength = 200;
    private const int MaximumWildcards = 8;
    private const int MaximumPathLength = 1024;

    private static readonly ContractFilePattern OpenApi = new("**/openapi.{yaml,json}");

    [Theory]
    [InlineData("openapi.yaml")]
    [InlineData("orders/openapi.yaml")]
    [InlineData("apis/refunds/openapi.json")]
    public void ALeadingDoubleStarMatchesTheRootFolderAndEverySubFolder(string path) => Assert.True(OpenApi.Matches(path));

    [Theory]
    [InlineData("README.md")]
    [InlineData("refunds/openapi-notes.md")]
    [InlineData("openapi.yml")]
    public void OtherFilesAreNotContracts(string path) => Assert.False(OpenApi.Matches(path));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("**/openapi.{yaml,json")]
    public void ABlankPatternOrOneThatIsNotAGlobIsRefused(string? pattern)
    {
        var refusal = Assert.Throws<ContractFilePatternInvalidException>(() => new ContractFilePattern(pattern));
        Assert.Equal(pattern ?? "null", refusal.Text);
    }

    [Theory]
    [InlineData("specs/[a-c]*.yaml", "specs/billing.yaml", true)]
    [InlineData("specs/[a-c]*.yaml", "specs/order.yaml", false)]
    [InlineData("specs/[!a-c]*.yaml", "specs/order.yaml", true)]
    [InlineData("specs/?.yaml", "specs/a.yaml", true)]
    [InlineData("specs/?.yaml", "specs/ab.yaml", false)]
    [InlineData("specs?a.yaml", "specs/a.yaml", false)]
    [InlineData("specs/\\*.yaml", "specs/*.yaml", true)]
    [InlineData("specs/\\*.yaml", "specs/a.yaml", false)]
    [InlineData("*/openapi.yaml", "a/b/openapi.yaml", false)]
    [InlineData("**/openapi.yaml", "a/b/openapi.yaml", true)]
    [InlineData("{orders,refunds}/*.{yaml,json}", "refunds/openapi.json", true)]
    [InlineData("{orders,refunds}/*.{yaml,json}", "claims/openapi.json", false)]
    [InlineData("openapi.{yaml,}", "openapi.", true)]
    [InlineData("specs/[a-c].yaml", "specs/a.yaml", true)]
    [InlineData("specs/[a-c].yaml", "specs/c.yaml", true)]
    [InlineData("specs/[a-c].yaml", "specs/-.yaml", false)]
    [InlineData("specs/[b-c].yaml", "specs/a.yaml", false)]
    [InlineData("specs/[a-b].yaml", "specs/c.yaml", false)]
    [InlineData("specs/[ab].yaml", "specs/b.yaml", true)]
    [InlineData("specs/[a-].yaml", "specs/-.yaml", true)]
    [InlineData("specs/[!a].yaml", "specs/!.yaml", true)]
    [InlineData("*", "a/b", false)]
    [InlineData("specs/order*", "specs/order-api", true)]
    [InlineData("specs/a*b", "specs/ac", false)]
    [InlineData("{a,b,c,d}/{e,f,g,h}.yaml", "d/h.yaml", true)]
    public void WildcardsClassesEscapesAndGroupsMatchAsAGlob(string pattern, string path, bool matches) =>
        Assert.Equal(matches, new ContractFilePattern(pattern).Matches(path));

    [Theory]
    [InlineData("specs/[a-c.yaml")]
    [InlineData("specs/[].yaml")]
    [InlineData("specs/[z-a].yaml")]
    [InlineData("specs/\\")]
    [InlineData("{a,{b,c}}/x.yaml")]
    [InlineData("{{a,b}}/x.yaml")]
    [InlineData("{a,b,c,d,e}/{a,b,c,d}.yaml")]
    public void AClassOrGroupLeftOpenOrStandingForTooManyGlobsIsRefused(string pattern) =>
        Assert.Equal(pattern, Assert.Throws<ContractFilePatternInvalidException>(() => new ContractFilePattern(pattern)).Text);

    [Fact]
    public void APatternLongerThanItsBoundIsRefused()
    {
        var longest = new string('a', MaximumLength - "/*.yaml".Length) + "/*.yaml";
        Assert.True(new ContractFilePattern(longest).Matches(longest.Replace("*", "x", StringComparison.Ordinal)));
        Assert.Throws<ContractFilePatternInvalidException>(() => new ContractFilePattern("b" + longest));
    }

    [Fact]
    public void APatternWithMoreWildcardsThanItsBoundIsRefused()
    {
        var most = new string('*', MaximumWildcards);
        Assert.True(new ContractFilePattern(most).Matches("anything/at/all"));
        Assert.Throws<ContractFilePatternInvalidException>(() => new ContractFilePattern(most + "?"));
    }

    [Fact]
    public void APatternBuiltToBacktrackStillMatchesALongPathAtOnce()
    {
        var pattern = new ContractFilePattern("**a**a**a**b");
        var clock = System.Diagnostics.Stopwatch.StartNew();

        Assert.False(pattern.Matches(new string('a', 4096)));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), "matched without backtracking");
    }

    [Fact]
    public void APathLongerThanItsBoundIsNeverAContract()
    {
        var every = new ContractFilePattern("**");
        var longest = string.Concat(Enumerable.Repeat("a/", MaximumPathLength / 2 - 1)) + "bc";
        Assert.Equal(MaximumPathLength, longest.Length);
        Assert.True(every.Matches(longest));
        Assert.False(every.Matches(longest + "c"));
    }

    [Fact]
    public void TwoPatternsWrittenAlikeAreEqual()
    {
        Assert.Equal(OpenApi, new ContractFilePattern("**/openapi.{yaml,json}"));
        Assert.Equal(OpenApi.GetHashCode(), new ContractFilePattern("**/openapi.{yaml,json}").GetHashCode());
        Assert.Equal("**/openapi.{yaml,json}", OpenApi.ToString());
        Assert.NotEqual(OpenApi, new ContractFilePattern("**/openapi.yaml"));
    }
}
