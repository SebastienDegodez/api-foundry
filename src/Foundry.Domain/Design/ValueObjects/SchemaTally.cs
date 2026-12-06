using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What <c>schema.inference v1</c> observed at one place of a body (PRD §8): the kinds of its values and, for objects
/// and arrays, what they held.
/// </summary>
internal sealed class SchemaTally
{
    private const string TypeKey = "type";
    private const string NullType = "null";
    private const string Conflict = "x-foundry-type-conflict";

    private readonly KindTally kinds = new();
    private readonly NestedTallies nested = new();

    internal void Add(IBodyValue value, InferenceBudget budget)
    {
        kinds.Add(value.Kind);
        value.NestInto(nested, budget);
    }

    internal int Present() => kinds.Present();

    /// <summary>
    /// Its JSON Schema: its type (<c>[string, "null"]</c> with <c>null</c>; <c>null</c> alone only when no masked value
    /// hid another type), its properties and required ones, or its items; none of that but the types and their counts on
    /// a conflict; no observed value ever.
    /// </summary>
    internal DocumentMapping Schema()
    {
        KindShares shares = kinds.Shares();
        if (shares.Conflict())
        {
            return Documents.Mapping(Conflict, shares.ConflictNode());
        }

        var entries = new OrderedDictionary<string, IDocumentNode>();
        if (TypeOf(shares) is { } type)
        {
            entries[TypeKey] = type;
        }

        foreach (var (key, node) in nested.Schema(kinds.Objects()))
        {
            entries[key] = node;
        }

        return new DocumentMapping(entries);
    }

    /// <summary>The fields under it, itself too when it is a conflict, the root of a body or items.</summary>
    internal void Unlisted(SchemaPath at, List<InferredField> into)
    {
        KindShares shares = kinds.Shares();
        if (shares.Conflict())
        {
            into.Add(Field(at, new Presence(Present(), Present()), shares));
        }

        ListNested(at, shares, into);
    }

    /// <summary>Itself, a property present in that many of the objects that could carry it, then its fields.</summary>
    internal void Listed(SchemaPath at, int of, List<InferredField> into)
    {
        KindShares shares = kinds.Shares();
        into.Add(Field(at, new Presence(Present(), of), shares));
        ListNested(at, shares, into);
    }

    /// <summary>How many member names under it were not written.</summary>
    internal int HiddenNames() => nested.HiddenNames(kinds.Objects());

    /// <summary>Adds what it observed to the target, as if the target had observed it.</summary>
    internal void MergeInto(SchemaTally target)
    {
        kinds.MergeInto(target.kinds);
        nested.MergeInto(target.nested);
    }

    private IDocumentNode? TypeOf(KindShares shares)
    {
        IReadOnlyList<KindShare> definite = shares.Definite();
        if (definite.Count != 0)
        {
            return Type(definite[0], shares.Has(ObservedKind.Null));
        }

        return shares.Shares.Count != 0 && kinds.Masked() == 0 ? Documents.Text(NullType) : null;
    }

    private static IDocumentNode Type(KindShare share, bool nullable)
    {
        DocumentText type = Documents.Text(share.Kind.Type());
        return nullable ? new DocumentSequence(new IDocumentNode[] { type, Documents.Text(NullType) }.ToValueList()) : type;
    }

    private void ListNested(SchemaPath at, KindShares shares, List<InferredField> into)
    {
        if (!shares.Conflict())
        {
            nested.Fields(at, kinds.Objects(), into);
        }
    }

    private static InferredField Field(SchemaPath at, Presence presence, KindShares shares) =>
        new(at, new FieldObservation(presence, shares));
}
