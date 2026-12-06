namespace Foundry.Domain.Design;

/// <summary>
/// Reads the JSON text of a declared example one level deep, with no library: the members of an object, the elements of an
/// array, each kept as JSON text. Writes a text as a JSON string. The text is well-formed: the contract reader writes it; a
/// value of another kind gives none.
/// </summary>
internal static class JsonText
{
    /// <summary>The members of a JSON object, by name, in their order; null for a value that is not an object.</summary>
    internal static OrderedDictionary<string, ExampleValue>? Members(ExampleValue value)
    {
        var cursor = new JsonCursor(value.Json);
        if (!cursor.Next('{'))
        {
            return null;
        }

        var members = new OrderedDictionary<string, ExampleValue>();
        var more = !cursor.Next('}');
        while (more)
        {
            var name = JsonStrings.Unquoted(cursor.ReadString());
            cursor.Next(':');
            members[name] = new ExampleValue(cursor.ReadValue());
            more = cursor.Next(',');
        }

        return members;
    }

    /// <summary>The elements of a JSON array, in their order; null for a value that is not an array.</summary>
    internal static IReadOnlyList<ExampleValue>? Elements(ExampleValue value)
    {
        var cursor = new JsonCursor(value.Json);
        if (!cursor.Next('['))
        {
            return null;
        }

        var elements = new List<ExampleValue>();
        var more = !cursor.Next(']');
        while (more)
        {
            elements.Add(new ExampleValue(cursor.ReadValue()));
            more = cursor.Next(',');
        }

        return elements;
    }

    /// <summary>The text as a JSON string.</summary>
    internal static string Quoted(string text) => JsonStrings.Quoted(text);
}
