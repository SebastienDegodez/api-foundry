using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>How a text is searched for many names at once (<see cref="InternalNames"/>, FR-607): the shortest and the longest, at its start and at its end.</summary>
public sealed class ManyInternalNamesTest
{
    private static readonly InternalNames Names = InternalNames.Of(["ab", "checkout-service", "ledger"], ["ledger entries"]);

    [Theory]
    [InlineData("ab", true)]
    [InlineData("see ab", true)]
    [InlineData("abs of the day", true)]
    [InlineData("checkout service", true)]
    [InlineData("the checkout-services", true)]
    [InlineData("a ledger", true)]
    [InlineData("the ledger entries, and a ledger", true)]
    [InlineData("the ledger entries", false)]
    [InlineData("cab, abc", false)]
    [InlineData("checkout", false)]
    [InlineData("checkout-server", false)]
    [InlineData("", false)]
    [InlineData("…", false)]
    public void Each_name_is_found_whole_wherever_it_is(string text, bool told) => Assert.Equal(told, Names.ToldBy(text));

    [Fact]
    public void Without_any_name_nothing_is_told() => Assert.False(InternalNames.Of([], []).ToldBy("ledger"));
}
