namespace Foundry.Domain.Design;

/// <summary>
/// The members of a JSON body whose text holds <c>{{</c>, which Microcks would read as a template of its own (E2.14),
/// declared or not, at any depth of its objects; a member of an array is not walked. Traffic is untrusted: a body
/// Foundry cannot read as an object holds none, and the walk stops at <see cref="Deepest"/> levels.
/// </summary>
internal static class TemplateMembers
{
    internal const int Deepest = 32;
    private const string Template = "{{";

    /// <summary>The paths, under that one, of the members of this body that hold a template.</summary>
    internal static IEnumerable<ValuePath> Of(ExampleValue body, ValuePath under) => Walked(body.Json, under, 0);

    private static IEnumerable<ValuePath> Walked(string json, ValuePath under, int depth)
    {
        if (depth >= Deepest)
        {
            return [];
        }

        return Readable(json) is { } members ? Templates(members, under, depth) : [];
    }

    private static IEnumerable<ValuePath> Templates(JsonMembers members, ValuePath under, int depth) =>
        members.Names().SelectMany(quoted => Member(members, new ExampleValue(quoted).Text(), under, depth));

    private static IEnumerable<ValuePath> Member(JsonMembers members, string name, ValuePath under, int depth)
    {
        ValuePath path = under.Property(name);
        string value = members.Member(name) ?? "";
        if (value.StartsWith('{'))
        {
            return Walked(value, path, depth + 1);
        }

        ExampleValue member = new(value);
        return member.IsText() && member.Text().Contains(Template, StringComparison.Ordinal) ? [path] : [];
    }

    private static JsonMembers? Readable(string json)
    {
        try
        {
            return JsonMembers.Of(json);
        }
        catch (Exception malformed) when (malformed is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }
}
