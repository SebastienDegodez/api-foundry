namespace Foundry.Domain.Contract;

/// <summary>
/// What a fact of a contract's shape says, and the table of <c>diff.classifier v1</c> (E1.14, PRD §8): the verdict of the
/// fact removed and added, in a request and in a response. Removing what a consumer relies on breaks it; a request that
/// now requires a field, or constrains a value it left free (a type, an enumeration), or narrows the types it accepts,
/// breaks the clients that do not send it; a response that may now answer a value, a type, a null, an alternative, a
/// shape once unresolved or a status clients do not know is risky for them.
/// </summary>
public sealed record FacetKind
{
    public static FacetKind Operation => Of("operation", Breaking(Compatible), Breaking(Compatible));

    public static FacetKind Response => Of("response", Breaking(Risky), Breaking(Risky));

    public static FacetKind Parameter => Of("parameter", Breaking(Compatible), Breaking(Compatible));

    /// <summary>A request or response body, declared at all.</summary>
    public static FacetKind Body => Of("body", Breaking(Compatible), Breaking(Compatible));

    public static FacetKind Property => Of("property", Breaking(Compatible), Breaking(Compatible));

    public static FacetKind Required => Of("required", Removed(ChangeVerdict.Compatible, ChangeVerdict.Breaking), Breaking(Compatible));

    /// <summary>A type the value may have: in a request, one more widens what is accepted, one less narrows it.</summary>
    public static FacetKind Type => Of("type", Breaking(Compatible), Breaking(Risky));

    /// <summary>
    /// A type constrains the value at all: in a request, a type where there was none constrains a free value, no type at
    /// all relaxes it.
    /// </summary>
    public static FacetKind Typed => Of("typed", Removed(ChangeVerdict.Compatible, ChangeVerdict.Breaking), Breaking(Risky));

    public static FacetKind Nullable => Of("nullable", Breaking(Compatible), Removed(ChangeVerdict.Compatible, ChangeVerdict.Risky));

    public static FacetKind Enumeration => Of("enumeration", Removed(ChangeVerdict.Compatible, ChangeVerdict.Breaking), Removed(ChangeVerdict.Risky, ChangeVerdict.Compatible));

    public static FacetKind EnumValue => Of("enum-value", Breaking(Compatible), Breaking(Risky));

    public static FacetKind Alternative => Of("alternative", Breaking(Compatible), Removed(ChangeVerdict.Compatible, ChangeVerdict.Risky));

    /// <summary>
    /// A local reference that names nothing: resolving it gives the place a shape its consumers never saw, risky for
    /// them; breaking one breaks the contract.
    /// </summary>
    public static FacetKind Unresolved => Of("unresolved", Removed(ChangeVerdict.Risky, ChangeVerdict.Breaking), Removed(ChangeVerdict.Risky, ChangeVerdict.Breaking));

    /// <summary>
    /// The schema a place references, by name: never compared itself (a schema renamed is the same shape), it names the
    /// alternative a schema referenced alone stands for beside a <c>oneOf</c> or an <c>anyOf</c>.
    /// </summary>
    // Stryker disable once String : internal name, never shown: a name is never compared, so never a change
    public static FacetKind Named => Of("named", Removed(ChangeVerdict.Compatible, ChangeVerdict.Compatible), Removed(ChangeVerdict.Compatible, ChangeVerdict.Compatible));

    /// <summary>
    /// The kinds a place holds for its owner (the operation, the response, the parameter, the body, the property and
    /// whether it is required), not for the schema at that place.
    /// </summary>
    private static readonly HashSet<FacetKind> Owned = [Operation, Response, Parameter, Body, Property, Required, Alternative];

    /// <summary>The kinds that hold every fact under their place.</summary>
    private static readonly HashSet<FacetKind> Holders = [Operation, Response, Parameter, Body, Property, Alternative];

    private readonly FlowVerdicts verdicts;

    private FacetKind(string identifier, FlowVerdicts verdicts)
    {
        Identifier = identifier;
        this.verdicts = verdicts;
    }

    /// <summary>The kind as written: <c>enum-value</c>.</summary>
    public string Identifier { get; }

    /// <summary>Whether the shape an unresolved reference gives once resolved is added as the reference is removed: it holds the other fact whatever its sign.</summary>
    public bool HoldsEitherSign => this == Unresolved;

    /// <summary>Whether a change of a fact of this kind is classified: a name is not.</summary>
    public bool Compared => this != Named;

    /// <summary>Whether a fact of this kind at a place says what the schema there is.</summary>
    public bool OfTheSchema => !Owned.Contains(this);

    public ChangeVerdict Verdict(MessageFlow flow, ChangeSign sign) => verdicts.Of(flow, sign);

    public bool Equals(FacetKind? other) => other is not null && Identifier == other.Identifier;

    public override int GetHashCode() => Identifier.GetHashCode(StringComparison.Ordinal);

    /// <summary>
    /// Whether a fact of this kind holds a fact of the other kind under its place: an operation, a response, a
    /// parameter, a body, a property or an alternative holds every fact under it; an enumeration holds its values, a type
    /// the fact that the value is typed at all, an unresolved reference the shape it gives.
    /// </summary>
    public bool Holds(FacetKind other) =>
        Holders.Contains(this) || (this == Enumeration && other == EnumValue) || (this == Type && other == Typed)
        || this == Unresolved;

    /// <summary>
    /// Whether a fact of this kind holds a fact of the other kind at its very place: an unresolved reference holds the
    /// shape it gives, never the property, the parameter, the body, the alternative or the other reference at its place,
    /// which hold it: no two changes ever hold each other.
    /// </summary>
    public bool HoldsAtItsPlace(FacetKind other) => this != Unresolved || (!Holders.Contains(other) && other != Unresolved);

    /// <summary>
    /// Whether the verdict of a fact of the other kind, held at the same place, decides the verdict of this one: whether
    /// a type is the first or the last at its place.
    /// </summary>
    public bool DecidedBy(FacetKind other) => this == Type && other == Typed;

    private static ChangeVerdict Compatible => ChangeVerdict.Compatible;

    private static ChangeVerdict Risky => ChangeVerdict.Risky;

    private static SignVerdicts Breaking(ChangeVerdict added) => new(ChangeVerdict.Breaking, added);

    private static SignVerdicts Removed(ChangeVerdict removed, ChangeVerdict added) => new(removed, added);

    private static FacetKind Of(string identifier, SignVerdicts request, SignVerdicts response) =>
        new(identifier, new FlowVerdicts(request, response));
}
