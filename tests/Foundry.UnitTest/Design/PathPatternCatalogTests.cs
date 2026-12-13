using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Xunit;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The path pattern catalog built from plain values (E2.8, E2.12): the paths grouped by the pattern they take, the
/// decisions of a person applied to it, and each distinct path decided once. No port, no Gherkin.
/// </summary>
public sealed class PathPatternCatalogTests
{
    private static readonly Decider Karim = new("karim");
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-03T15:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void GroupsThePathsByThePatternTheyTakeInTheOrderTheyArrived()
    {
        var catalog = Catalog(["/carts/7f3a", "/orders/history", "/carts/9b2c"], []);

        var groups = catalog.Grouped();

        Assert.Equal(["/carts/{cartId}", "/orders/history"], groups.Select(group => group.Decided.Pattern.Text()));
        Assert.Equal(2, groups[0].Calls());
        Assert.Equal(PatternStatus.Proposed, groups[0].Decided.Status);
    }

    [Fact]
    public void AConfirmationMarksThePatternConfirmed()
    {
        var catalog = Catalog(["/carts/7f3a"], [new PathPatternDecided(new PathConfirmation(Pattern("/carts/{cartId}")), Stamp())]);

        var group = Assert.Single(catalog.Grouped());

        Assert.Equal(PatternStatus.Confirmed, group.Decided.Status);
    }

    [Fact]
    public void ACorrectionRenamesThePatternForEveryPathThatFitsIt()
    {
        var catalog = Catalog(
            ["/carts/7f3a", "/carts/9b2c"],
            [new PathPatternDecided(new PathCorrection(Pattern("/carts/{cartId}"), Pattern("/carts/{bagId}")), Stamp())]);

        var group = Assert.Single(catalog.Grouped());

        Assert.Equal("/carts/{bagId}", group.Decided.Pattern.Text());
        Assert.Equal(PatternStatus.Corrected, group.Decided.Status);
        Assert.Equal(2, group.Calls());
    }

    [Fact]
    public void TheDecidedPatternOfAPathIsTheOneItsGroupTakes()
    {
        var catalog = Catalog(["/carts/7f3a", "/orders/history"], []);

        var decided = catalog.Decided();

        Assert.Equal("/carts/{cartId}", decided(new ObservedPath("/carts/7f3a")).Pattern.Text());
        Assert.Equal("/orders/history", decided(new ObservedPath("/orders/history")).Pattern.Text());
    }

    private static PathPatternCatalog Catalog(string[] paths, IEnumerable<PathPatternDecided> decided) =>
        new([], paths.Select(path => new ObservedPath(path)), [], decided);

    private static PathDecisionStamp Stamp() => new(Karim, Now);

    private static PathPattern Pattern(string text) => PathPattern.Parse(text, NamingOrigin.Person());
}
