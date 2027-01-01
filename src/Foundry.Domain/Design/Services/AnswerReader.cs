namespace Foundry.Domain.Design;

/// <summary>
/// Reads an answer as the schema names it (E2.3): walks it with what the query selects, so that a field nobody asked is left aside, undoes
/// the aliases and unfolds the fragments on the type of each object. The schema allows the query
/// (<see cref="AskedSelection.Fits"/>). Gives none for an object whose type cannot be known. The answer is well-formed JSON, of bounded depth.
/// </summary>
internal sealed class AnswerReader(AnswerTypes types)
{
    /// <summary>The fields read of one answer, its objects times what is asked of them: a query and an answer are hostile together.</summary>
    private const long MostRead = 1_000_000;

    private const char Opening = '{';

    internal static bool IsTooLarge(AskedSelection asked, ExampleValue answer) => (long)asked.Size() * answer.Json.Count(Opening) > MostRead;

    internal ReadAnswer? Read(string type, AskedSelection asked, ExampleValue answer)
    {
        if (!types.IsObject(type))
        {
            return ReadAnswer.Whole(answer);
        }

        if (JsonText.Elements(answer) is { } elements)
        {
            return Elements([.. elements.Select(element => Read(type, asked, element))]);
        }

        return JsonText.Members(answer) is { } members ? Object(type, asked, members) : ReadAnswer.Whole(answer);
    }

    private static ReadAnswer? Elements(IReadOnlyList<ReadAnswer?> read) => read.Contains(null)
        ? null
        : new ReadAnswer(new ExampleValue("[" + string.Join(',', read.Select(element => element!.Value!.Json)) + "]"), [.. read.SelectMany(element => element!.Places).Distinct()]);

    private ReadAnswer? Object(string place, AskedSelection asked, OrderedDictionary<string, ExampleValue> members)
    {
        if (types.Of(place, asked, members) is not { } type)
        {
            return null;
        }

        var read = asked.Kept(type, types).Select(field => (Name: field.Name(), Answer: Field(type, field, members))).ToList();
        return read.Any(field => field.Answer is null)
            ? null
            : new ReadAnswer(
                new ExampleValue("{" + string.Join(',', read.Where(field => field.Answer!.Value is not null).Select(field => JsonText.Quoted(field.Name) + ":" + field.Answer!.Value!.Json)) + "}"),
                [.. types.IsAbstract(place) ? [new AnswerPlace(FieldPath.Root(), AnswerPlaceKind.OfSeveralTypes)] : Array.Empty<AnswerPlace>(), .. read.SelectMany(field => field.Answer!.Under(field.Name))]);
    }

    private ReadAnswer? Field(string type, SelectedField field, OrderedDictionary<string, ExampleValue> members)
    {
        if (field.TakesArguments())
        {
            return ReadAnswer.Without(AnswerPlaceKind.WithArguments);
        }

        if (field.Name() == AnswerTypes.TypeName)
        {
            return ReadAnswer.Whole(new ExampleValue(JsonText.Quoted(type)));
        }

        return members.TryGetValue(field.Field.Alias, out var value) ? Read(types.OfField(type, field.Name())!, field.Within, value) : ReadAnswer.Without(AnswerPlaceKind.Missing);
    }
}
