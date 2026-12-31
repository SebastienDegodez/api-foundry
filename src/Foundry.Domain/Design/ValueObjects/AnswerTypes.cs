using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The types of a GraphQL schema whose values are objects, by name: what an answer is read with (E2.3). A name it does not hold is a scalar.</summary>
public sealed record AnswerTypes(IReadOnlyDictionary<string, AnswerType> Named)
{
    /// <summary>The field by which GraphQL gives the type of an object.</summary>
    internal const string TypeName = "__typename";

    private const string Text = "String";

    internal bool IsObject(string type) => Named.ContainsKey(type);

    /// <summary>Whether an object at that place says its type itself: a union, an interface.</summary>
    internal bool IsAbstract(string type) => IsObject(type) && !Named[type].Objects.Contains(type);

    /// <summary>Whether an object of that type is one of those; every object is when none is named.</summary>
    internal bool Holds(string? some, string type) => some is null || Named.TryGetValue(some, out var found) && found.Objects.Contains(type);

    /// <summary>The type of that field, its lists left aside; none for a field the type does not have.</summary>
    internal string? OfField(string type, string field) => field == TypeName ? Text : Named[type].Fields.GetValueOrDefault(field);

    /// <summary>The fields of an object of that type, in the order of the schema.</summary>
    internal IEnumerable<string> FieldsOf(string type) => Named[type].Fields.Keys;

    /// <summary>The type of the object at that place; none when it is of several and the answer does not say which.</summary>
    internal string? Of(string place, AskedSelection asked, IReadOnlyDictionary<string, ExampleValue> members)
    {
        if (!IsAbstract(place))
        {
            return place;
        }

        var given = asked.TypeNames().Select(members.GetValueOrDefault).FirstOrDefault(name => name is not null)?.Text();
        return given is not null && Holds(place, given) ? given : null;
    }
}

/// <summary>A type whose values are objects: the types they may be, itself for an object type, and the type of each of its fields.</summary>
public sealed record AnswerType(ValueList<string> Objects, IReadOnlyDictionary<string, string> Fields);
