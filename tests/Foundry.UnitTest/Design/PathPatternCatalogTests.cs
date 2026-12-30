using Foundry.Domain.Design;
using Xunit;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The path pattern catalog built from plain values (E2.8, E2.12): the paths grouped by the pattern they
/// take, and each distinct path decided once. No port, no Gherkin.
/// </summary>
public sealed class PathPatternCatalogTests
{
    [Fact]
    public void GroupsThePathsByThePatternTheyTakeInTheOrderTheyArrived()
    {
        var catalog = Catalog(["/carts/7f3a", "/orders/history", "/carts/9b2c"]);

        var groups = catalog.Grouped();

        Assert.Equal(["/carts/{cartId}", "/orders/history"], groups.Select(group => group.Decided.Pattern.Text()));
        Assert.Equal(2, groups[0].Calls());
        Assert.Equal(PatternStatus.Proposed, groups[0].Decided.Status);
    }

    [Fact]
    public void TheDecidedPatternOfAPathIsTheOneItsGroupTakes()
    {
        var catalog = Catalog(["/carts/7f3a", "/orders/history"]);

        var decided = catalog.Decided();

        Assert.Equal("/carts/{cartId}", decided(new ObservedPath("/carts/7f3a")).Pattern.Text());
        Assert.Equal("/orders/history", decided(new ObservedPath("/orders/history")).Pattern.Text());
    }

    private static PathPatternCatalog Catalog(string[] paths) =>
        new(ContractPathTemplates.Of([]), paths.Select(path => new ObservedPath(path)), [], []);
}
