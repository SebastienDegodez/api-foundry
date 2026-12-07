namespace Foundry.UnitTest.Proposal;

using Foundry.Domain.SharedKernel;

/// <summary>The text of a value list (a shared kernel type, printed <c>[a, b]</c>).</summary>
public sealed class ValueListTextTests
{
    [Fact]
    public void AValueListPrintsItsItemsInBrackets() => Assert.Equal("[a, b]", new ValueList<string>(["a", "b"]).ToString());
}
