using System.Globalization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>What names a mock and what a pull request changes in the sandbox repository (FR-604).</summary>
public sealed class SandboxValuesTest
{
    private static readonly SandboxFile Kept = File("mocks/acme-payments--lumen-bank/openapi.json", "a");
    private static readonly SandboxFile Gone = File("mocks/acme-orders--lumen-bank/openapi.json", "b");

    [Theory]
    [InlineData("acme-payments", "acme-payments--lumen-bank")]
    [InlineData("v2", "v2--lumen-bank")]
    public void A_name_of_plain_words_is_kept(string api, string expected) => Assert.Equal(expected, NameOf(api));

    // Two APIs whose names differ by what a path cannot hold never share a mock.
    [Theory]
    [InlineData("Acme Payments", "acme-payments-")]
    [InlineData("acme--payments", "acme-payments-")]
    [InlineData("../acme/payments", "acme-payments-")]
    [InlineData("-acme-payments", "acme-payments-")]
    [InlineData("acme-payments\n", "acme-payments-")]
    [InlineData("支払い", "")]
    public void Any_other_name_is_rewritten_with_the_print_of_the_name(string api, string start)
    {
        var name = NameOf(api);

        Assert.StartsWith(start, name, StringComparison.Ordinal);
        Assert.Matches(@"\A[a-z0-9]+(-[a-z0-9]+)*--lumen-bank\z", name);
        Assert.Equal(start.Length + 8 + "--lumen-bank".Length, name.Length);
    }

    [Fact]
    public void Names_rewritten_alike_stay_apart() =>
        Assert.Equal(4, ((string[])["Acme Payments", "acme payments", "acme--payments", "acme-payments"]).Select(NameOf).Distinct().Count());

    [Fact]
    public void What_is_no_longer_wanted_is_removed_and_what_is_held_stays()
    {
        var tree = SandboxTree.Of([File("README.md", "x"), File(".github/workflows/ci.yml", "x"), Kept, Gone]);
        var none = new HashSet<PartnerMockName>();

        Assert.True(tree.ChangeTo([Kept, Gone], none).IsEmpty);
        Assert.Equal(new SandboxChange([], [Gone.Path]), tree.ChangeTo([Kept], none));
        Assert.True(tree.ChangeTo([Kept], new HashSet<PartnerMockName> { PartnerMockName.Of(new ApiName("acme-orders"), new PartnerCompanyId("lumen-bank")) }).IsEmpty);
        Assert.Equal(new SandboxChange([File(Kept.Path, "c")], []), tree.ChangeTo([File(Kept.Path, "c"), Gone], none));
    }

    [Theory]
    [InlineData("README.md", true)]
    [InlineData("LICENSE", true)]
    [InlineData(".gitignore", true)]
    [InlineData("mocks/a--b/openapi.json", true)]
    [InlineData(".github/CODEOWNERS", true)]
    [InlineData("src/main.py", false)]
    [InlineData("docs/README.md", false)]
    [InlineData("mocks", false)]
    [InlineData(".githubber/x", false)]
    public void A_repository_that_holds_anything_else_is_not_dedicated(string path, bool dedicated) =>
        Assert.Equal(dedicated ? [] : [path.Split('/')[0]], SandboxTree.Of([File(path, "x")]).Foreign());

    [Fact]
    public void One_pull_request_writes_whole_mocks_and_stays_within_what_a_forge_tells()
    {
        var written = Enumerable.Range(0, 21).SelectMany(index => (string[])[Path(index, "examples.yaml"), Path(index, "openapi.json")]).Select(path => File(path, "x")).ToValueList();
        var removed = Enumerable.Range(0, 201).Select(index => Path(index + 100, "openapi.json")).ToValueList();

        var first = new SandboxChange(written, removed).First();

        Assert.Equal((40, 200), (first.Written.Count, first.Removed.Count));
        Assert.Equal(20, first.Written.Select(file => file.Path.Split('/')[1]).Distinct().Count());
    }

    [Fact]
    public void Two_changes_are_the_same_by_what_they_change_whatever_the_order()
    {
        var change = new SandboxChange([Kept, Gone], ["a", "b"]);

        Assert.True(change.IsThatOf(new SandboxChange([Gone, Kept], ["b", "a"])));
        Assert.False(change.IsThatOf(new SandboxChange([Gone, File(Kept.Path, "other")], ["b", "a"])));
        Assert.False(change.IsThatOf(new SandboxChange([Gone, Kept], ["b"])));
    }

    private static string NameOf(string api) => PartnerMockName.Of(new ApiName(api), new PartnerCompanyId("lumen-bank")).Value;

    private static string Path(int index, string file) => "mocks/api-" + index.ToString("000", CultureInfo.InvariantCulture) + "--lumen-bank/" + file;

    private static SandboxFile File(string path, string text) => new(path, BlobId.Of(text));
}
