using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>An algorithm reference as PRD §8 writes it, and what a team switched off (E1.12). Ports of AlgorithmRefTest and DisabledAlgorithmsTest.</summary>
public sealed class AlgorithmTests
{
    private static readonly AlgorithmReference Boundary = new("boundary.values", 1);

    [Fact]
    public void WritesItselfAsThePrdDoes() => Assert.Equal("boundary.values v1", Boundary.Text());

    [Fact]
    public void SwitchesOffEveryVersionOfTheAlgorithmItNames()
    {
        var disabled = DisabledAlgorithms.Of(["boundary.values"]);
        Assert.True(disabled.Disables(Boundary));
        Assert.True(disabled.Disables(new AlgorithmReference("boundary.values", 2)));
        Assert.False(disabled.Disables(new AlgorithmReference("state.transitions", 1)));
    }

    [Fact]
    public void KeepsTheOrderItWasWrittenInAndEachNameOnce() =>
        Assert.Equal([new AlgorithmName("b"), new AlgorithmName("a")], DisabledAlgorithms.Of([" b ", "a", "b", "", "  "]).Names);

    [Fact]
    public void SwitchesNothingOffByDefault()
    {
        Assert.Empty(DisabledAlgorithms.None().Names);
        Assert.False(DisabledAlgorithms.None().Disables(Boundary));
    }

    [Fact]
    public void AnAlgorithmNameIsNotBlank()
    {
        Assert.Throws<ArgumentException>(() => new AlgorithmName(" "));
        Assert.Throws<ArgumentException>(() => new AlgorithmName(null!));
    }
}
