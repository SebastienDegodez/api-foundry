namespace Foundry.Domain.Contract;

/// <summary>One difference between a contract and the one proposed to replace it (E1.14): a fact of its shape removed or added.</summary>
public sealed record ContractChange(ShapeFact Fact, ChangeSign Sign)
{
    /// <summary>Its verdict by the table of <c>diff.classifier v1</c>, alone.</summary>
    public ChangeVerdict Verdict => Fact.Facet.Kind.Verdict(Fact.Place.Flow, Sign);

    /// <summary>
    /// Whether this change holds the other one: an operation, a response, a parameter, a body, a property or an
    /// alternative removed or added with the facts under it, an enumeration with its values, a type with the fact that
    /// the value is typed, of the same sign; an unresolved reference with the shape it gives, of either sign.
    /// </summary>
    public bool Holds(ContractChange other) =>
        !Equals(other) && SameSignOrEither(other) && Fact.Facet.Kind.Holds(other.Fact.Facet.Kind)
        && HoldsAtItsPlace(other) && Fact.Place.Encloses(other.Fact.Place);

    private bool SameSignOrEither(ContractChange other) => Sign == other.Sign || Fact.Facet.Kind.HoldsEitherSign;

    private bool HoldsAtItsPlace(ContractChange other) => Fact.Place.Equals(other.Fact.Place)
        ? Fact.Facet.Kind.HoldsAtItsPlace(other.Fact.Facet.Kind)
        : Fact.Facet.Kind.HoldsUnderItsPlace && (Fact.Facet.Kind.HoldsArguments || !Fact.Place.HasAsArgument(other.Fact.Place));

    /// <summary>
    /// Whether this other change is the type a client sends widened to one that takes the values it sends (<see cref="Contract.Facet.IsCoercedTo"/>):
    /// its calls pass, but those that send the value by a variable declared of the former type.
    /// </summary>
    internal bool IsCoercedBy(ContractChange other) =>
        Sign == ChangeSign.Removed && other.Sign == ChangeSign.Added && Fact.Place.Flow == MessageFlow.Request && Fact.Facet.IsCoercedTo(other.Fact.Facet);
}
