namespace Foundry.UnitTest.Proposal;

using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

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

    private const string Note = "\n\nCut to fit GitHub: the review page shows every change.\n";

    private static readonly ProposalId Proposal = new("p-1");

    private static readonly ProposalSubject Pastry = new(ApiIdentity.Of("API Pastry", "2.0"), new FileStem("api-pastry-2.0"));

    private static readonly PullRequestMarkdown Writer =
        new(new Wording(), new ReviewPage(new Uri("https://foundry.example/review")));

    [Fact]
    public void WritesTheSummaryTheFilesThenTheChangesBySeverityEachBreakingOneLinkedToItsReview()
    {
        PullRequestText text = Writer.Write(Proposal, new PullRequestDescription.Described(Pastry,
            ["examples/api-pastry-2.0.examples.yaml", "api-pastry-2.0.yaml"], 2,
            [
                new PullRequestDescription.SeverityGroup(Severity.Breaking, [Key("GET /pastry/{name}", "nominal")]),
                new PullRequestDescription.SeverityGroup(Severity.Compatible, [Key("GET /pastry", "nominal"), Key("GET /pastry", "empty")]),
            ]), Language.English);

        Assert.Equal("Examples for API Pastry 2.0", text.Title.Value);
        Assert.Equal(
            "2 examples for API Pastry 2.0.\n\n## Files\n\n"
            + "- `examples/api-pastry-2.0.examples.yaml`\n- `api-pastry-2.0.yaml`\n"
            + "\n## Breaking (1)\n\n"
            + "- [GET /pastry/{name} · nominal](https://foundry.example/review?proposal=p-1#GET%20%2Fpastry%2F%7Bname%7D%20nominal)\n"
            + "\n## Compatible (2)\n\n- GET /pastry · nominal\n- GET /pastry · empty\n",
            text.Body.Value);
    }

    [Fact]
    public void ATitleOfGitHubsLimitIsKeptWholeALongerOneCutWithAnEllipsis()
    {
        string api = new('a', PullRequestTitle.Limit - "Examples for  1.0".Length);
        string longer = api + "bcd";

        Assert.Equal("Examples for " + api + " 1.0", Title(api));
        Assert.Equal(("Examples for " + longer)[..(PullRequestTitle.Limit - 1)] + "…", Title(longer));
    }

    [Fact]
    public void ATitleIsNeverCutInsideACharacter()
    {
        string api = new string('a', PullRequestTitle.Limit - 2 - "Examples for ".Length) + "😀b";

        Assert.Equal("Examples for " + api[..^3] + "…", Title(api));
    }

    [Fact]
    public void ABodyOfGitHubsLimitIsKeptWhole()
    {
        string written = Body(Paths(0, 1)).Body.Value;
        List<string> paths = Paths(PullRequestBody.Limit - written.Length, 1);

        Assert.Equal(PullRequestBody.Limit, Body(paths).Body.Value.Length);
        Assert.DoesNotContain("Cut to fit GitHub", Body(paths).Body.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void ALongerBodyIsCutAfterItsLastWholeLineThenSaysSo()
    {
        List<string> paths = Paths(0, 1000);
        string whole = "1000 examples for API Pastry 2.0.\n\n## Files\n\n"
            + string.Join("\n", paths.Select(path => "- `" + path + "`")) + "\n";

        string written = Body(paths).Body.Value;

        Assert.True(written.Length <= PullRequestBody.Limit, written.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.EndsWith(Note, written, StringComparison.Ordinal);
        string kept = written[..^Note.Length];
        Assert.StartsWith(kept + "\n", whole, StringComparison.Ordinal);
        Assert.True(kept.Length > PullRequestBody.Limit - Note.Length - 80, "only the last line that does not fit is cut");
    }

    private static string Title(string api) =>
        Writer.Write(Proposal, new PullRequestDescription.Described(
            new ProposalSubject(ApiIdentity.Of(api, "1.0"), new FileStem("api")), [], 0, []), Language.English).Title.Value;

    private static PullRequestText Body(List<string> paths) =>
        Writer.Write(Proposal, new PullRequestDescription.Described(Pastry, [.. paths], paths.Count, []), Language.English);

    /// <summary>That many paths of 70 characters, the last one longer by that much.</summary>
    private static List<string> Paths(int longer, int count) =>
        [.. Enumerable.Range(0, count).Select(index =>
            "examples/" + index.ToString("D4", System.Globalization.CultureInfo.InvariantCulture) + new string('x', 57)
            + (index == count - 1 ? new string('y', longer) : ""))];

    private static ReviewItemKey Key(string operation, string example) => new(new OperationKey(operation), new ItemName(example));

    /// <summary>The words of the English message bundle, a title on two lines to show it is written on one.</summary>
    private sealed class Wording : IPullRequestWording
    {
        public string Title(Language language, string api) => "Examples\nfor " + api;

        public string Summary(Language language, int examples, string api) => examples + " examples for " + api + ".";

        public string FilesHeading(Language language) => "Files";

        public string GroupHeading(Language language, Severity severity, int changes) =>
            (severity == Severity.Breaking ? "Breaking (" : "Compatible (") + changes + ")";

        public string Truncated(Language language) => "Cut to fit GitHub: the review page shows every change.";
    }
}
