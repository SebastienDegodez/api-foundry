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
    public static FacetKind Named => NeverCompared("named");

    /// <summary>One side of a channel of an Events API, or a channel whose direction is not said: removed, it breaks those who listen to it or write to it.</summary>
    public static FacetKind Channel => Of("channel", Breaking(Compatible), Breaking(Compatible));

    /// <summary>
    /// A message of a channel: one more the API sends reaches subscribers that never saw it, one more it receives obliges no
    /// sender; one less breaks both.
    /// </summary>
    public static FacetKind Message => Of("message", Breaking(Compatible), Breaking(Risky));

    /// <summary>What is written there in a language Foundry does not compare: <c>Avro</c>.</summary>
    public static FacetKind Format => NeverCompared("format");

    /// <summary>What is written there refers to another file, or to nothing the contract holds.</summary>
    public static FacetKind Elsewhere => NeverCompared("elsewhere");

    /// <summary>A channel whose direction the contract does not say: nothing tells what a change of it breaks, but its removal.</summary>
    public static FacetKind Unsaid => NeverCompared("unsaid");

    /// <summary>The digest of what is written whole in a language Foundry does not compare: the same one is the same content.</summary>
    public static FacetKind Written => NeverCompared("written");

    /// <summary>The major version of AsyncAPI a message is written in: never compared, it tells whether its name may be written otherwise.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Edition => NeverCompared("edition");

    /// <summary>A message gives itself its name, rather than takes that of its place: never compared, those who receive it may tell it by this very name.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind OwnName => NeverCompared("own-name");

    /// <summary>What a type of a GraphQL schema is: an object, an enumeration, a scalar.</summary>
    public static FacetKind Nature => Of("nature", Breaking(Compatible), Breaking(Risky));

    /// <summary>
    /// A value that is never null, as GraphQL writes it (<c>String!</c>): a client that reads it loses that promise when it is removed,
    /// one that sends it may no longer send null when it is added.
    /// </summary>
    public static FacetKind NonNull => Of("non-null", Removed(ChangeVerdict.Compatible, ChangeVerdict.Breaking), Breaking(Compatible));

    /// <summary>An object type a union or an interface may stand for: one more is a type clients never saw.</summary>
    public static FacetKind Member => Of("member", Breaking(Compatible), Breaking(Risky));

    /// <summary>An interface an object type implements: a client may read the object by it.</summary>
    public static FacetKind Implements => Of("implements", Breaking(Compatible), Breaking(Compatible));

    /// <summary>The value an argument or a field of a GraphQL API takes when the client leaves it out: another one changes what its call does.</summary>
    public static FacetKind Default => Of("default", Removed(ChangeVerdict.Risky, ChangeVerdict.Compatible), Removed(ChangeVerdict.Risky, ChangeVerdict.Compatible));

    /// <summary>What the schema says it will remove (<c>@deprecated</c>): announced, it breaks nobody yet.</summary>
    public static FacetKind Deprecated => Of("deprecated", Removed(ChangeVerdict.Compatible, ChangeVerdict.Compatible), Removed(ChangeVerdict.Compatible, ChangeVerdict.Compatible));

    /// <summary>An input type of which exactly one field is given (<c>@oneOf</c>).</summary>
    public static FacetKind OnlyOne => Of("only-one", Removed(ChangeVerdict.Compatible, ChangeVerdict.Breaking), Removed(ChangeVerdict.Compatible, ChangeVerdict.Breaking));

    /// <summary>A type a GraphQL schema names without declaring it: nothing tells what it is.</summary>
    public static FacetKind Undeclared => NeverCompared("undeclared");

    /// <summary>
    /// A field of a message of a gRPC service: removed, the exchanges go on without it, but the code that reads or writes it, and the
    /// exchanges in JSON, do not; added, nobody reads it yet.
    /// </summary>
    public static FacetKind Field => Both("field", Removed(Risky, Compatible));

    /// <summary>A method that sends its message, or answers it, as a stream: neither side reads the other way.</summary>
    public static FacetKind Stream => Both("stream", Breaking(ChangeVerdict.Breaking));

    /// <summary>Another message in place of the one a method takes or gives.</summary>
    public static FacetKind Exchanged => Both("exchanged", Breaking(ChangeVerdict.Breaking));

    /// <summary>
    /// The number that stands for a field or a value on the wire is another one: who keeps the former code reads a wrong value, or none,
    /// without any error.
    /// </summary>
    public static FacetKind Renumbered => Both("renumbered", Breaking(ChangeVerdict.Breaking));

    /// <summary>The same number, or the same place, under another name: the exchanges go on, but for those in JSON, and the code generated again changes.</summary>
    public static FacetKind Renamed => Both("renamed", Removed(Risky, Risky));

    /// <summary>A type the former code does not read.</summary>
    public static FacetKind Retyped => Both("retyped", Breaking(ChangeVerdict.Breaking));

    /// <summary>A type written alike on the wire: read by the former code, but for a value it cannot hold.</summary>
    public static FacetKind RetypedAlike => Both("retyped-alike", Removed(Risky, Risky));

    /// <summary>A field enters or leaves an exclusive choice (<c>oneof</c>) other fields are in: setting one of them now erases another, or no longer does.</summary>
    public static FacetKind Regrouped => Both("regrouped", Breaking(ChangeVerdict.Breaking));

    /// <summary>A field enters or leaves an exclusive choice it is alone in, or the choice is renamed with all its fields.</summary>
    public static FacetKind RegroupedAlike => Both("regrouped-alike", Removed(Risky, Risky));

    /// <summary>Whether a field tells that it was left out (<c>optional</c>): the exchanges are the same, the code generated is not.</summary>
    public static FacetKind Presence => Both("presence", Removed(Risky, Risky));

    /// <summary>A number a field or a value gave up, or that was reserved, which nothing keeps from being used again with another meaning.</summary>
    public static FacetKind Unreserved => Both("unreserved", Removed(Risky, Risky));

    /// <summary>A number reserved, because it had another meaning, that a field or a value takes.</summary>
    public static FacetKind Reused => Both("reused", Breaking(ChangeVerdict.Breaking));

    /// <summary>What a <c>.proto</c> file says it will remove (<c>deprecated = true</c>): announced, it breaks nobody yet.</summary>
    public static FacetKind Obsolete => Both("obsolete", Removed(Compatible, Compatible));

    // What a .proto file writes, compared as the changes above say (GrpcAlignment), never by itself.

    /// <summary>A message or an enumeration of a gRPC service is described there.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Described => NeverCompared("described");

    /// <summary>The number of a field or of a value.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Number => NeverCompared("number");

    /// <summary>The type of a field, with whether it is repeated.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Typing => NeverCompared("typing");

    /// <summary>The type of the field, or of its items, is an enumeration.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind OfNumbers => NeverCompared("of-numbers");

    /// <summary>The exclusive choice a field is in.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Grouping => NeverCompared("grouping");

    /// <summary>The field tells whether it was left out.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Explicit => NeverCompared("explicit");

    /// <summary>Numbers no field nor value may take: <c>4</c>, <c>10 to 12</c>.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Reserved => NeverCompared("reserved");

    /// <summary>The message a method takes or gives.</summary>
    // Stryker disable once String : internal name, never shown: it is never compared, so never a change
    public static FacetKind Exchanges => NeverCompared("exchanges");

    /// <summary>
    /// The kinds a place holds for its owner (the operation, the response, the parameter, the body, the property and
    /// whether it is required, the channel and the message), not for the schema at that place.
    /// </summary>
    private static readonly HashSet<FacetKind> Owned = [Operation, Response, Parameter, Body, Property, Required, Alternative, Channel, Message, Field];

    /// <summary>The kinds that hold every fact under their place.</summary>
    private static readonly HashSet<FacetKind> Holders = [Operation, Response, Parameter, Body, Property, Alternative, Channel, Message, Field];

    /// <summary>The kinds that tell what Foundry does not compare at their place.</summary>
    private static readonly HashSet<FacetKind> Marks = [Format, Elsewhere, Unsaid, Undeclared];

    /// <summary>The kinds that help the comparison and are no change themselves.</summary>
    private static readonly HashSet<FacetKind> Aids = [Named, Written, Edition, OwnName, Described, Number, Typing, OfNumbers, Grouping, Explicit, Reserved, Exchanges];

    /// <summary>What a fact holds of another kind, whatever holds every fact apart: each pair changes as one.</summary>
    private static readonly HashSet<(FacetKind Holder, FacetKind Held)> Pairs =
        [(Enumeration, EnumValue), (Type, Typed), (Type, NonNull), (Required, NonNull), (EnumValue, Deprecated), (EnumValue, Obsolete)];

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

    /// <summary>Whether a change of a fact of this kind is classified: a name is not, nor what Foundry does not compare.</summary>
    public bool Compared => !Aids.Contains(this) && !NotCompared;

    /// <summary>Whether a fact of this kind tells that Foundry does not compare what is at its place.</summary>
    public bool NotCompared => Marks.Contains(this);

    /// <summary>Whether a fact of this kind holds every fact under its place.</summary>
    public bool HoldsItsPlace => Holders.Contains(this);

    /// <summary>Whether a fact of this kind at a place says what the schema there is.</summary>
    public bool OfTheSchema => !Owned.Contains(this);

    public ChangeVerdict Verdict(MessageFlow flow, ChangeSign sign) => verdicts.Of(flow, sign);

    public bool Equals(FacetKind? other) => other is not null && Identifier == other.Identifier;

    public override int GetHashCode() => Identifier.GetHashCode(StringComparison.Ordinal);

    /// <summary>
    /// Whether a fact of this kind holds a fact of the other kind under its place: an operation, a response, a
    /// parameter, a body, a property, an alternative, a channel or a message holds every fact under it; an enumeration holds its values, a type
    /// the fact that the value is typed at all, an unresolved reference the shape it gives. In a GraphQL schema, a type holds whether it
    /// and its items may be null, a required flag that its value may not, a value of an enumeration that it is deprecated.
    /// </summary>
    public bool Holds(FacetKind other) => Holders.Contains(this) || this == Unresolved || Pairs.Contains((this, other));

    /// <summary>
    /// Whether a fact of this kind is about a number and nothing else: it holds no other fact and decides of none, and thousands may be at the
    /// place of one message.
    /// </summary>
    internal bool OfANumber => this == Unreserved || this == Reused;

    /// <summary>Whether a fact of this kind holds what is under its place too: a required flag says nothing of the items of its list.</summary>
    public bool HoldsUnderItsPlace => this != Required;

    /// <summary>Whether a fact of this kind holds the arguments under its place too: the type a field gives says nothing of what it asks.</summary>
    public bool HoldsArguments => this != Type;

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

    /// <summary>A kind no change of which is ever classified: it has no verdict of its own.</summary>
    // Stryker disable once all : a kind never compared is never a change, so its verdicts are never read
    private static FacetKind NeverCompared(string identifier) => Of(identifier, Removed(Compatible, Compatible), Removed(Compatible, Compatible));

    /// <summary>A kind of the same verdicts in what a client sends and in what it reads: each side has the former code.</summary>
    private static FacetKind Both(string identifier, SignVerdicts verdicts) => Of(identifier, verdicts, verdicts);

    private static FacetKind Of(string identifier, SignVerdicts request, SignVerdicts response) =>
        new(identifier, new FlowVerdicts(request, response));
}
