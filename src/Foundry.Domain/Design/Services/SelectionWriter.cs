namespace Foundry.Domain.Design;

/// <summary>
/// Writes, from the schema, what a call asked of an answer that <see cref="AnswerReader"/> reads: each field by its name, and under a union or
/// an interface one named fragment per type the answer holds. Nothing of the text of the client is copied.
/// </summary>
internal sealed class SelectionWriter(AnswerTypes types)
{
    private readonly List<string> fragments = [];

    internal GraphQlSelection Written(string type, AskedSelection asked, ExampleValue answer) => new(Selected(type, asked, [answer]), string.Join(' ', fragments));

    private string Selected(string place, AskedSelection asked, IEnumerable<ExampleValue> answers)
    {
        if (!types.IsObject(place))
        {
            return string.Empty;
        }

        var objects = answers.SelectMany(Objects).ToLookup(members => types.Of(place, asked, members)!);
        return types.IsAbstract(place)
            ? "{ " + AnswerTypes.TypeName + string.Concat(objects.Select(some => Spread(some.Key, Fields(some.Key, asked, some, AnswerTypes.TypeName)))) + " }"
            : "{ " + (Fields(place, asked, objects[place], string.Empty) is { Length: > 0 } fields ? fields : AnswerTypes.TypeName) + " }";
    }

    private static IEnumerable<OrderedDictionary<string, ExampleValue>> Objects(ExampleValue answer) =>
        JsonText.Elements(answer)?.SelectMany(Objects) ?? (JsonText.Members(answer) is { } members ? [members] : []);

    private string Fields(string type, AskedSelection asked, IEnumerable<OrderedDictionary<string, ExampleValue>> objects, string but) => string.Join(' ', asked.Of(type, types)
        .DistinctBy(field => field.Name())
        .Where(field => field.Field.Called.Arguments.Count == 0 && field.Name() != but)
        .Select(field => (field.Name() + " " + Selected(types.OfField(type, field.Name())!, field.Within, objects.Select(members => members.GetValueOrDefault(field.Field.Alias)).OfType<ExampleValue>())).TrimEnd()));

    private string Spread(string type, string fields)
    {
        if (fields.Length == 0)
        {
            return string.Empty;
        }

        var name = type + "_" + (fragments.Count + 1);
        fragments.Add("fragment " + name + " on " + type + " { " + fields + " }");
        return " ..." + name;
    }
}
