using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An answer under the names of the schema, none when it does not give the place, and what is said of its places.</summary>
internal sealed record ReadAnswer(ExampleValue? Value, ValueList<AnswerPlace> Places)
{
    internal static ReadAnswer Whole(ExampleValue value) => new(value, []);

    internal static ReadAnswer Without(AnswerPlaceKind kind) => new(null, [new AnswerPlace(FieldPath.Root(), kind)]);

    /// <summary>Whether a path is at such a place or within it.</summary>
    internal bool Holds(AnswerPlaceKind kind, ValuePath path) => At(kind).Any(path.IsWithin);

    /// <summary>The places of that kind, each once, in the body of the response.</summary>
    internal IEnumerable<ValuePath> At(AnswerPlaceKind kind) => Places.Where(place => place.Kind == kind).Select(place => place.Path.InResponseBody()).Distinct();

    /// <summary>The same places, seen from the object that holds the answer under that name.</summary>
    internal IEnumerable<AnswerPlace> Under(string name) => Places.Select(place => place with { Path = new FieldPath([name, .. place.Path.Names]) });
}

/// <summary>A place of an answer, and what is said of it.</summary>
internal sealed record AnswerPlace(FieldPath Path, AnswerPlaceKind Kind);

/// <summary>What is said of a place of an answer.</summary>
internal enum AnswerPlaceKind
{
    /// <summary>The query asks for it and the answer does not give it.</summary>
    Missing,

    /// <summary>It was asked with arguments, which the query of an example does not give.</summary>
    WithArguments,

    /// <summary>It is of a type among several, and the design describes one of them alone.</summary>
    OfSeveralTypes,
}
