namespace Foundry.Domain.Design;

/// <summary>
/// An observed value whose content is not read: a string, a number, a boolean, <c>null</c>, a masked string, or an
/// object or array nested too deep.
/// </summary>
internal sealed record BodyScalar(ObservedKind Kind) : IBodyValue
{
    public void NestInto(NestedTallies nested, InferenceBudget budget)
    {
        // nothing nested is read
    }
}
