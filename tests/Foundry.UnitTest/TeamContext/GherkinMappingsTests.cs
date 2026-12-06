using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>The section gherkin of .foundry/mappings.yaml (story #18, PRD §14). Port of GherkinMappingsTest.java.</summary>
public sealed class GherkinMappingsTests
{
    private static readonly OperationKey Order = new("POST /orders");

    [Fact]
    public void AMappingHasASourceAndAnOperation()
    {
        Assert.Throws<ArgumentException>(() => new GherkinMapping(" ", Order));
        Assert.Throws<ArgumentException>(() => new GherkinMapping(null!, Order));
        Assert.Throws<ArgumentException>(() => new GherkinMapping("features/a.feature#b", null!));
    }

    [Fact]
    public void TheMappingsKeepTheirFileOrderAndCannotChange()
    {
        var scenarios = new List<GherkinMapping> { new("features/a.feature#b", Order) };
        var mappings = new GherkinMappings([.. scenarios], []);
        scenarios.Clear();

        Assert.Equal([new GherkinMapping("features/a.feature#b", Order)], mappings.Scenarios);
        // Java asserts UnsupportedOperationException on steps().add(null): a ValueList offers no way to add at all.
        Assert.False(typeof(System.Collections.IList).IsAssignableFrom(mappings.Steps.GetType()));
        Assert.Equal(new GherkinMappings([], []), GherkinMappings.None());
    }
}
