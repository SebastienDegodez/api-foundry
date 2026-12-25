using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>Whose values an agent may read (NFR-02): every origin named here, so that a new kind is closed until someone decides.</summary>
public sealed class ExampleMakingTest
{
    [Theory]
    [InlineData("contract")]
    [InlineData("technique")]
    [InlineData("gherkin")]
    [InlineData("reviewer")]
    [InlineData("generator")]
    [InlineData("expression")]
    [InlineData("ai")]
    public void An_agent_reads_an_example_whose_every_value_has_an_open_origin(string origin)
    {
        Assert.True(Made(origin).IsReadableByAgents());
        Assert.True(Made(origin, "contract").IsReadableByAgents());
        Assert.False(Made("contract", origin, "traffic").IsReadableByAgents());
    }

    [Theory]
    [InlineData("traffic")]
    [InlineData("masked")]
    [InlineData("dictionary")]
    [InlineData("memory")]
    [InlineData("arazzo")]
    [InlineData("dispatch")]
    [InlineData("ai-skill")]
    [InlineData("unknown")]
    [InlineData("a-kind-to-come")]
    public void An_agent_does_not_read_an_example_that_holds_one_value_of_another_origin(string origin)
    {
        Assert.False(Made(origin).IsReadableByAgents());
        Assert.False(Made("contract", origin).IsReadableByAgents());
    }

    [Fact]
    public void An_agent_does_not_read_an_example_without_known_origin() => Assert.False(Made().IsReadableByAgents());

    // The hidden values of an observed call may all have been replaced: what is left still comes from the calls of a team.
    [Fact]
    public void An_agent_does_not_read_an_example_the_traffic_gave_whatever_the_origins_of_its_values() =>
        Assert.False((Made("generator", "contract") with { Answer = new ExampleAnswer("traffic", "201") }).IsReadableByAgents());

    private static ExampleMaking Made(params string[] origins) => new(new ExampleAnswer("nominal", "201"), origins.ToValueList());
}
