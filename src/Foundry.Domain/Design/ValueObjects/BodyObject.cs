namespace Foundry.Domain.Design;

/// <summary>An observed JSON object: its members, by name, in their order.</summary>
internal sealed record BodyObject(BodyMembers Members) : IBodyValue
{
    public ObservedKind Kind => ObservedKind.Object;

    public void NestInto(NestedTallies nested, InferenceBudget budget) => nested.AddMembers(Members, budget);
}
