using System.Globalization;
using Foundry.Application.Catalogue;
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

        var change = new SandboxChange(written, removed);
        var together = change.WritesBut(new HashSet<string> { "api-003--lumen-bank" });

        Assert.Equal((40, 0), (together.Written.Count, together.Removed.Count));
        Assert.Equal(20, together.Mocks().Count);
        Assert.DoesNotContain("api-003--lumen-bank", together.Mocks());
        Assert.Equal([Path(3, "examples.yaml"), Path(3, "openapi.json")], change.WritesOf("api-003--lumen-bank").Written.Select(file => file.Path));
        Assert.Equal((0, 200), (change.Removals().Written.Count, change.Removals().Removed.Count));
    }

    [Fact]
    public void A_refused_mock_loses_all_it_had_and_no_other_does()
    {
        var change = SandboxTree.Of([Kept, Gone]).Without(new SandboxChange([Kept], [Gone.Path]), new HashSet<string> { "acme-payments--lumen-bank" });

        Assert.Equal([Gone.Path, Kept.Path], change.Removed);
    }

    // A folder name is held within 255 bytes by every file system a workflow runs on.
    [Fact]
    public void A_very_long_name_is_shortened_and_stays_apart()
    {
        var long1 = NameOf(new string('a', 300));
        var long2 = NameOf(new string('a', 301));

        Assert.NotEqual(long1, long2);
        Assert.All([long1, long2], name => Assert.InRange(name.Length, 1, 200));
        Assert.Equal(new string('a', 90) + "--lumen-bank", NameOf(new string('a', 90)));
    }

    [Theory]
    [InlineData("foundry/mocks", true)]
    [InlineData("foundry/mocks-removed", true)]
    [InlineData("foundry/mock-acme-payments--lumen-bank", true)]
    [InlineData("foundry/workflow-0123456789ab", false)]
    [InlineData("feature/mocks", false)]
    [InlineData("foundry/mock-é~relu", false)]
    public void The_branches_of_the_mocks_are_known(string branch, bool known) => Assert.Equal(known, SandboxPullRequest.IsOfMocks(branch));

    [Theory]
    [InlineData(SandboxProposalState.Waiting, 60, false)]
    [InlineData(SandboxProposalState.Outdated, 60, false)]
    [InlineData(SandboxProposalState.Ready, 4, false)]
    [InlineData(SandboxProposalState.Ready, 5, true)]
    [InlineData(SandboxProposalState.Held, 0, true)]
    [InlineData(SandboxProposalState.Refused, 0, true)]
    public void A_pull_request_awaits_a_person_once_refused_or_held_or_not_merged_after_five_minutes(SandboxProposalState state, int minutes, bool awaits)
    {
        var now = new DateTimeOffset(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);
        var proposal = new SandboxProposal(SandboxPullRequest.MocksBranch, 1, "head", new Uri("https://github.com/acme-org/sandbox/pull/1"), new SandboxChange([], []), state) { CheckedAt = now.AddMinutes(-minutes) };

        Assert.Equal(awaits, proposal.AwaitsAPerson(now));
    }

    // A removal is what a decision waits for, sooner than a mock to write again.
    [Theory]
    [InlineData(SandboxProposalState.Refused, false, 5, true)]
    [InlineData(SandboxProposalState.Refused, false, 4, false)]
    [InlineData(SandboxProposalState.Refused, true, 30, true)]
    [InlineData(SandboxProposalState.Refused, true, 29, false)]
    [InlineData(SandboxProposalState.Ready, false, 60, false)]
    [InlineData(SandboxProposalState.Held, true, 60, false)]
    public void Only_a_change_its_check_refused_is_proposed_again_after_a_while(SandboxProposalState state, bool writes, int minutes, bool again)
    {
        var now = new DateTimeOffset(2026, 12, 9, 14, 0, 0, TimeSpan.Zero);
        var change = new SandboxChange(writes ? [Kept] : [], [Gone.Path]);
        var proposal = new SandboxProposal(SandboxPullRequest.MocksBranch, 1, "head", new Uri("https://github.com/acme-org/sandbox/pull/1"), change, state) { CheckedAt = now.AddMinutes(-minutes) };

        Assert.Equal(again, proposal.IsToRetry(now));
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
