using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractEvolutions;

/// <summary>Where a change stands in a contract and how it reads there, at the edges of its text.</summary>
public sealed class ContractRevisionTest
{
    private const string Ten = "1\n2\n3\n4\n5\n6\n7\n8\n9\nten\n";

    [Theory]
    [InlineData(Ten, "5", "five", 2, " 2, 3, 4,-5,+five, 6, 7, 8")]
    [InlineData(Ten, "1", "one", 1, "-1,+one, 2, 3, 4")]
    [InlineData(Ten, "ten", "10", 7, " 7, 8, 9,-ten,+10")]
    [InlineData(Ten, "5\n", "", 2, " 2, 3, 4,-5, 6, 7, 8")]
    [InlineData(Ten, "5\n6", "56", 2, " 2, 3, 4,-5,-6,+56, 7, 8, 9")]
    [InlineData(Ten, "\n5", "\nfive\n5", 1, " 1, 2, 3, 4,+five, 5, 6, 7, 8")]
    [InlineData("a\nb", "b", "c", 1, " a,-b,+c")]
    [InlineData("a\r\nb\r\nc\r\n", "b", "d", 1, " a,-b,+d, c")]
    [InlineData("\na", "a", "b", 1, " ,-a,+b")]
    public void A_change_reads_with_the_three_lines_around_it(string contract, string before, string after, int line, string lines)
    {
        var passage = Assert.Single(Revised(contract, (before, after)).Changes()).Passage;

        Assert.Equal(lines, string.Join(',', Diff.Of(passage.Lines)));
        Assert.Equal(line, passage.Line);
    }

    [Theory]
    [InlineData(20_000, 1)]
    [InlineData(20_001, 0)]
    public void What_is_around_a_change_in_a_very_long_line_is_left_out(int around, int shown)
    {
        var contract = "a" + new string('x', around);

        var lines = Assert.Single(Revised(contract, ("a", "b")).Changes()).Passage.Lines;

        Assert.Equal(1 + (shown * around), lines.Stream().First().Text.Length);
    }

    [Fact]
    public void Every_change_is_made_whatever_the_order_they_are_given_in() =>
        Assert.Equal("1\n2\n3\n4\nfive, or so\n6\n7\n8\nnine\n10\n", Revised(Ten, ("9\n", "nine\n"), ("5", "five, or so"), ("ten", "10")).Revised());

    [Fact]
    public void A_passage_that_overlaps_itself_stands_more_than_once() =>
        Assert.Equal(1, Assert.Throws<EvolutionPassageAmbiguousException>(() => Revised("aaa", ("aa", "b"))).Edit);

    [Theory]
    [InlineData("a # note", "a \0\0\0\0\0\0")]
    [InlineData("# note", "\0\0\0\0\0\0")]
    public void What_hides_a_comment_is_no_passage(string contract, string searched) =>
        Assert.Equal(1, Assert.Throws<EvolutionPassageNotFoundException>(() => new ContractWords(contract, searched).RevisedBy([new ContractEdit("\0\0\0\0\0\0", "")])).Edit);

    [Theory]
    [InlineData("other-team", "Karim", "claude-code", "acme-payments", "why", "ab", "c")]
    [InlineData("checkout-team", "Lina", "claude-code", "acme-payments", "why", "ab", "c")]
    [InlineData("checkout-team", "Karim", "cursor", "acme-payments", "why", "ab", "c")]
    [InlineData("checkout-team", "Karim", "claude-code", "acme-orders", "why", "ab", "c")]
    [InlineData("checkout-team", "Karim", "claude-code", "acme-payments", "because", "ab", "c")]
    [InlineData("checkout-team", "Karim", "claude-code", "acme-payments", "why", "a", "bc")]
    [InlineData("checkout-team", "Karim", "claude-code", "acme-payments", "why", "ab", "d")]
    public void Another_proposal_has_another_identifier(string team, string person, string client, string api, string reason, string before, string after)
    {
        var known = IdOf("checkout-team", "Karim", "claude-code", "acme-payments", "why", "ab", "c");

        Assert.Matches("^[0-9a-f]{64}$", known.Value);
        Assert.NotEqual(known, IdOf(team, person, client, api, reason, before, after));
    }

    private static EvolutionId IdOf(string team, string person, string client, string api, string reason, string before, string after) =>
        EvolutionId.Of(new EvolutionAuthor(new TeamSpaceId(team), new ProposingAgent(person, client)), new ApiName(api), new EvolutionRequest(reason, [new ContractEdit(before, after)]));

    private static ContractRevision Revised(string contract, params (string Before, string After)[] edits) =>
        new ContractWords(contract, contract).RevisedBy([.. edits.Select(edit => new ContractEdit(edit.Before, edit.After))]);
}
