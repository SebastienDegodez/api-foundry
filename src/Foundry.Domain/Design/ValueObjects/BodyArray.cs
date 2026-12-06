using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An observed JSON array: its elements, in their order.</summary>
internal sealed record BodyArray(ValueList<IBodyValue> Elements) : IBodyValue
{
    public ObservedKind Kind => ObservedKind.Array;

    public void NestInto(NestedTallies nested, InferenceBudget budget) => nested.AddElements(Elements, budget);
}
