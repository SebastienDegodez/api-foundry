using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The places a call asked of an answer, by the names of the schema and whatever the answer is: a field asked twice counts once, one asked with
/// arguments has no place. Nothing within a scalar.
/// </summary>
internal sealed record AskedPlaces(IReadOnlyDictionary<string, AskedPlaces> Named)
{
    /// <summary>The most fields said of one call: no person reads more, and the client chooses how many there are.</summary>
    internal const int MostLacking = 200;

    private static readonly AskedPlaces Scalar = new(new Dictionary<string, AskedPlaces>());

    /// <summary>What is asked at a place of that type; within a union or an interface, whose types only an answer tells, what is asked of any of them.</summary>
    internal static AskedPlaces Of(string? type, AskedSelection asked, AnswerTypes types)
    {
        var known = type is not null && types.IsObject(type) && !types.IsAbstract(type) ? type : null;
        var fields = known is null ? asked.OfAny() : asked.Kept(known, types);
        return new AskedPlaces(fields.Where(field => !field.TakesArguments())
            .ToDictionary(field => field.Name(), field => Of(known is null ? null : types.OfField(known, field.Name()), field.Within, types)));
    }

    /// <summary>The answer of an operation that is a scalar, which the design describes as a field of that name.</summary>
    internal static AskedPlaces Only(string name) => new(new Dictionary<string, AskedPlaces> { [name] = Scalar });

    /// <summary>How many scalars are asked.</summary>
    internal int Count() => Named.Count == 0 ? 1 : Named.Values.Sum(within => within.Count());

    internal bool Holds(FieldPath path) => path.IsRoot() || Named.TryGetValue(path.Head(), out var within) && within.Holds(path.Tail());

    /// <summary>The fields of the schema that were not asked, in its order, the first <see cref="MostLacking"/>: none of a union or an interface, whose fields depend on the type.</summary>
    internal IEnumerable<FieldPath> Lacking(string type, AnswerTypes types) => Named.Count == 0 || !types.IsObject(type) || types.IsAbstract(type)
        ? []
        : types.FieldsOf(type).SelectMany(field => Named.TryGetValue(field, out var within)
            ? within.Lacking(types.OfField(type, field)!, types).Select(path => new FieldPath([field, .. path.Names]))
            : [FieldPath.Of(field)]).Take(MostLacking);
}
