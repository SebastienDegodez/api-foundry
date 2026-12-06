namespace Foundry.UnitTest.Proposal;

using Foundry.Application.Proposal;

/// <summary>Port of PullRequestMarkdownTest.java: what a producer named is escaped in the pull request text.</summary>
public sealed class PullRequestMarkdownTests
{
    [Theory]
    [InlineData("SOLD_OUT", "SOLD_OUT")]
    [InlineData("declared.error 409 order_id SOLD_OUT", "declared.error 409 order_id SOLD_OUT")]
    [InlineData("_private", "\\_private")]
    [InlineData("trailing_", "trailing\\_")]
    [InlineData("a _b_ c", "a \\_b\\_ c")]
    [InlineData("__init__", "\\_\\_init\\_\\_")]
    [InlineData("*bold*", "\\*bold\\*")]
    [InlineData("[x](https://evil.example)", "\\[x\\](https://evil.example)")]
    [InlineData("ping @octocat", "ping \\@octocat")]
    [InlineData("# heading", "\\# heading")]
    [InlineData("a\\b", "a\\\\b")]
    public void EscapesWhatMarkdownReadsButAnUnderscoreInsideAWord(string named, string written) =>
        Assert.Equal(written, PullRequestMarkdown.Escaped(named));

    [Theory]
    [InlineData("examples/a.yaml", "`examples/a.yaml`")]
    [InlineData("a`b", "``a`b``")]
    [InlineData("`x", "`` `x ``")]
    [InlineData("x`", "`` x` ``")]
    [InlineData("a``b", "```a``b```")]
    public void ACodeSpanNoBacktickOfTheTextCanCloseEarly(string path, string written) =>
        Assert.Equal(written, PullRequestMarkdown.Code(path));
}
