using System.Globalization;

namespace Foundry.Domain.Contract;

/// <summary>
/// What changes between two versions of a gRPC service told in the same words (<see cref="GrpcAlignment"/>) and that no fact gone or come
/// tells by itself, each as one fact, beside theirs: a number, a type, an exclusive choice, a number nothing reserves. The rules are those of
/// Protocol Buffers on updating a message (protobuf.dev, « Updating A Message Type »).
/// </summary>
internal sealed class GrpcDifferences
{
    private readonly GrpcVersion former;
    private readonly GrpcVersion proposed;

    private GrpcDifferences(GrpcVersion former, GrpcVersion proposed)
    {
        this.former = former;
        this.proposed = proposed;
    }

    private GrpcElements Before => former.Elements;

    private GrpcElements After => proposed.Elements;

    /// <summary>These facts with, of the version in force, what a field no longer is and, of the version proposed, what changes.</summary>
    internal static (ShapeFacts Current, ShapeFacts Proposed) Beside(ShapeFacts before, ShapeFacts after)
    {
        var differences = new GrpcDifferences(GrpcVersion.Of(before), GrpcVersion.Of(after));
        var told = differences.Told().ToList();
        return (new ShapeFacts(before.Values.Concat(Of(told, ChangeSign.Removed))), new ShapeFacts(after.Values.Concat(Of(told, ChangeSign.Added))));
    }

    private static IEnumerable<ShapeFact> Of(IEnumerable<ContractChange> told, ChangeSign sign) => told.Where(change => change.Sign == sign).Select(change => change.Fact);

    private IEnumerable<ContractChange> Told() =>
        Before.Exchanges().SelectMany(ExchangedAt).Concat(Before.Types().Where(type => After.Hold(type, FacetKind.Described)).SelectMany(TypeAt));

    /// <summary>Another message at the place of the one a method exchanged.</summary>
    private IEnumerable<ContractChange> ExchangedAt(FactPlace place) => Changed(place, FacetKind.Exchanges) is { } values ? [Come(place, FacetKind.Exchanged, values.Text())] : [];

    private IEnumerable<ContractChange> TypeAt(FactPlace type)
    {
        var kept = Before.MembersOf(type).Where(IsKept).ToList();
        return kept.SelectMany(MemberAt).Concat(GroupingsOf(kept)).Concat(NumbersOf(type));
    }

    private bool IsKept(FactPlace member) => After.Hold(member, FacetKind.Field) || After.Hold(member, FacetKind.EnumValue);

    private IEnumerable<ContractChange> MemberAt(FactPlace member)
    {
        IReadOnlyList<ContractChange> renumbered = Changed(member, FacetKind.Number) is { } numbers ? [Come(member, FacetKind.Renumbered, numbers.Text())] : [];
        return TypesOf(member) is { } types
            ? [.. renumbered, Come(member, IsReadAs(member, types) ? FacetKind.RetypedAlike : FacetKind.Retyped, types.Text())]
            : renumbered;
    }

    /// <summary>Its types, when they are not the same one: under one name too, when a message becomes an enumeration, or the other way round.</summary>
    private WasAndBecomes? TypesOf(FactPlace member) =>
        Changed(member, FacetKind.Typing) ?? (Before.ValueAt(member, FacetKind.Typing) is { } kept && IsOfAnotherKind(GrpcType.Of(kept).Item) ? new WasAndBecomes(kept, kept) : null);

    private bool IsOfAnotherKind(string type) => former.Vocabulary.PlaceOf(type) is { } was && proposed.Vocabulary.PlaceOf(type) is { } becomes && !was.IsOfTheKindOf(becomes);

    private bool IsReadAs(FactPlace member, WasAndBecomes types)
    {
        var (was, becomes) = (GrpcType.Of(types.Was), GrpcType.Of(types.Becomes));
        return was.IsReadAs(becomes, WireTypeOf(Before, member, was), WireTypeOf(After, member, becomes));
    }

    private static WireType WireTypeOf(GrpcElements elements, FactPlace member, GrpcType type) =>
        elements.Hold(member, FacetKind.OfNumbers) ? WireType.OfEnumeration(type.Item) : WireType.Of(type.Item);

    /// <summary>
    /// What changes of the exclusive choices of these fields, and of whether a field that stays out of them tells that it was left out. A choice
    /// whose fields, among those both versions have, are the same before and after erases none more, nor less.
    /// </summary>
    private IEnumerable<ContractChange> GroupingsOf(IReadOnlyList<FactPlace> kept)
    {
        var sizes = new GrpcGroupings(kept.Select(GroupingsAt));
        return kept.SelectMany(member => GroupingsAt(member) is var groups && groups.Was == groups.Becomes ? PresenceAt(member) : [Regrouped(member, groups, sizes)]);
    }

    private WasAndBecomes GroupingsAt(FactPlace member) => new(Before.ValueAt(member, FacetKind.Grouping) ?? string.Empty, After.ValueAt(member, FacetKind.Grouping) ?? string.Empty);

    private static ContractChange Regrouped(FactPlace member, WasAndBecomes groups, GrpcGroupings sizes)
    {
        var kind = sizes.HoldTheSame(groups) ? FacetKind.RegroupedAlike : FacetKind.Regrouped;
        return groups.Becomes.Length == 0 ? Gone(member, kind, groups.Was) : Come(member, kind, groups.Becomes);
    }

    private IEnumerable<ContractChange> PresenceAt(FactPlace member)
    {
        if (TypesOf(member) is not null || Before.Hold(member, FacetKind.Explicit) == After.Hold(member, FacetKind.Explicit))
        {
            return [];
        }

        return [Before.Hold(member, FacetKind.Explicit) ? Gone(member, FacetKind.Presence, string.Empty) : Come(member, FacetKind.Presence, string.Empty)];
    }

    /// <summary>The numbers given up without being reserved, and those reserved that are taken.</summary>
    private IEnumerable<ContractChange> NumbersOf(FactPlace type)
    {
        var (was, reserved) = (ReservedIn(Before, type), ReservedIn(After, type));
        var used = After.MembersOf(type).ToLookup(member => NumberIn(After, member));
        return
        [
            .. was.Except(reserved, used.Select(number => number.Key)).Select(numbers => Come(type, FacetKind.Unreserved, numbers)),
            .. Before.MembersOf(type).Where(member => !IsKept(member)).Select(member => (Member: member, Number: NumberIn(Before, member)))
                .Where(gone => !reserved.Hold(gone.Number) && !used.Contains(gone.Number)).Select(gone => Come(gone.Member, FacetKind.Unreserved, Text(gone.Number))),
            .. used.Where(number => was.Hold(number.Key)).SelectMany(number => number.Select(member => Come(type, FacetKind.Reused, $"{member.Segments[^1]} = {Text(number.Key)}"))),
        ];
    }

    private static ReservedNumbers ReservedIn(GrpcElements elements, FactPlace type) => ReservedNumbers.Of(elements.ValuesAt(type, FacetKind.Reserved));

    private static long NumberIn(GrpcElements elements, FactPlace member) => long.Parse(elements.ValueAt(member, FacetKind.Number)!, CultureInfo.InvariantCulture);

    private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>What a fact of this kind says there in each version, when it is not the same; none when one of them has no such fact.</summary>
    private WasAndBecomes? Changed(FactPlace place, FacetKind kind) =>
        Before.ValueAt(place, kind) is { } was && After.ValueAt(place, kind) is { } becomes && was != becomes ? new WasAndBecomes(was, becomes) : null;

    private static ContractChange Come(FactPlace place, FacetKind kind, string value) => new(new ShapeFact(place, new Facet(kind, value)), ChangeSign.Added);

    private static ContractChange Gone(FactPlace place, FacetKind kind, string value) => new(new ShapeFact(place, new Facet(kind, value)), ChangeSign.Removed);
}
