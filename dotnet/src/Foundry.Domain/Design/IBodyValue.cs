namespace Foundry.Domain.Design;

/// <summary>
/// One value of an observed JSON body, as <see cref="BodyReader"/> read it: an object, an array or a scalar of some
/// <see cref="ObservedKind"/>.
/// </summary>
internal interface IBodyValue
{
    ObservedKind Kind { get; }

    /// <summary>Adds what it holds, its members or its elements, to these tallies.</summary>
    void NestInto(NestedTallies nested, InferenceBudget budget);
}
