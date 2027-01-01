using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.UnitTest.ContractTextReading;

/// <summary>What is a comment in a contract, and what only looks like one: every other character stays as its team wrote it.</summary>
public sealed class YamlUncommentedContractsTest
{
    [Theory]
    [InlineData("a: 1 # note\nb: 2\n", "a: 1 #…\nb: 2\n")]
    [InlineData("# one\n# two\na: 1", "#…\n#…\na: 1")]
    [InlineData("a: 1\r\n# one\r\nb: 2 # two\r\n", "a: 1\r\n#…\r\nb: 2 #…\r\n")]
    [InlineData("a: 'x # y'\nb: \"x # y\"\nc: x#y\nd: '#/components'\n", "a: 'x # y'\nb: \"x # y\"\nc: x#y\nd: '#/components'\n")]
    [InlineData("a: |\n  # kept\n  text\nb: 2 # gone\n", "a: |\n  # kept\n  text\nb: 2 #…\n")]
    [InlineData("a: | # gone\n  text\n", "a: | #…\n  text\n")]
    [InlineData("a:\n  # gone\n  b: [1, # gone\n    2]\n", "a:\n  #…\n  b: [1, #…\n    2]\n")]
    [InlineData("a: été 😀 # gone 😀\nb: 2 # gone\n", "a: été 😀 #…\nb: 2 #…\n")]
    [InlineData("\uFEFFa: 1 # gone\nb: 2\n", "a: 1 #…\nb: 2\n")]
    [InlineData("\uFEFF# gone\nb: 2\n", "#…\nb: 2\n")]
    [InlineData("a: 1\n# last", "a: 1\n#…")]
    [InlineData("{\n\t\"a\": \"#b\"\n}", "{\n\t\"a\": \"#b\"\n}")]
    public void A_comment_is_marked_where_it_was_and_nothing_else_moves(string contract, string shown) =>
        Assert.Equal(shown, new YamlUncommentedContracts().WithoutComments(contract));

    [Theory]
    [InlineData("a: 'never closed # x")]
    [InlineData("a: [1 # x")]
    [InlineData("!![ # x")]
    [InlineData("a: \"\\UFFFFFFFF\" # x")]
    [InlineData("a: 1 # x\n---\nb: 2")]
    public void A_contract_it_cannot_read_is_refused_rather_than_shown_with_its_comments(string contract) =>
        Assert.Throws<CatalogueContractUnavailableException>(() => new YamlUncommentedContracts().WithoutComments(contract));

    [Fact]
    public void A_contract_too_long_to_be_read_is_refused() =>
        Assert.Throws<CatalogueContractUnavailableException>(() => new YamlUncommentedContracts().WithoutComments("a: " + new string('x', 4 * 1024 * 1024)));
}
