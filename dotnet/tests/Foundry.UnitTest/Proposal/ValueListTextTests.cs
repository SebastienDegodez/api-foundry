namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.SharedKernel;

/// <summary>The text of a value list (a shared kernel type, its Java-like printing kept there).</summary>
public sealed class ValueListTextTests
{
    [Fact]
    public void AValueListPrintsAsAJavaList() => Assert.Equal("[a, b]", new ValueList<string>(["a", "b"]).ToString());
}
