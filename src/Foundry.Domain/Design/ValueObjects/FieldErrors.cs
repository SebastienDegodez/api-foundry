using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The errors of one field of the root type, as the server gave them (E2.16), and what it gave under <c>data</c> beside them.</summary>
internal sealed record FieldErrors(ValueList<ObservedError> Errors, DataForm Data)
{
    /// <summary>The most errors an example keeps: no person reads more.</summary>
    internal const int Most = 20;

    /// <summary>The class of the answer: its codes, whatever their order and how many times each; the same for all those without a code.</summary>
    internal FieldPartition Partition() => new("errors " + string.Join(' ', Errors.Select(error => error.Code()).OfType<string>().Distinct().Order(StringComparer.Ordinal).Select(JsonText.Quoted)));

    /// <summary>The example with these errors, each path under the names of the schema: what the mock gives back, whatever the aliases of the client.</summary>
    internal Example Told(Example example, SelectedField asked)
    {
        var told = Errors.Select(error => new ToldError(error, asked.Named(error.Path()))).ToList();
        var body = new ExampleValue(Before(example.Response().Payload!.Body!.Json) + "\"errors\":[" + string.Join(',', told.Select(error => error.Json())) + "]}");
        var answered = new Example(example.Key(), example.Label(),
            new ExampleExchange(example.Request(), example.Response() with { Payload = example.Response().Payload! with { Body = body } }), example.Values());
        return told.Index().Aggregate(answered, (kept, error) => error.Item.Traced(kept, ValuePath.ResponseBody().Property("errors").Element(error.Index)));
    }

    private string Before(string data) => Data switch
    {
        DataForm.Given => data[..^1] + ",",
        DataForm.Null => "{\"data\":null,",
        _ => "{",
    };
}

/// <summary>An error of an observed answer: a JSON object, of which only the message, the path and the code are read.</summary>
internal sealed record ObservedError(JsonMembers Members)
{
    /// <summary>A longer text is no code.</summary>
    internal const int LongestCode = 100;

    /// <summary>The errors of a JSON array, what is no object left aside; none for anything else.</summary>
    internal static IReadOnlyList<ObservedError> In(string? json) =>
        [.. (json is null ? null : JsonText.Elements(new ExampleValue(json)) ?? [])?.Where(error => error.Json.StartsWith('{')).Select(error => new ObservedError(JsonMembers.Of(error.Json))) ?? []];

    /// <summary>A message every client reads: empty when the server gives none.</summary>
    internal ExampleValue Message() => Text(Members.Member("message")) ?? new ExampleValue("\"\"");

    internal string? Code() => Text(JsonMembers.Of(Members.Member("extensions") ?? string.Empty).Member("code"))?.Text() is { Length: > 0 and <= LongestCode } code ? code : null;

    internal IReadOnlyList<ExampleValue> Path() => JsonText.Elements(new ExampleValue(Members.Member("path") ?? FieldAnswer.Nothing)) ?? [];

    /// <summary>The name, in the answer, of the field of the root type it comes from.</summary>
    internal string? Root() => Path() is [var first, ..] && first.IsText() ? first.Text() : null;

    private static ExampleValue? Text(string? json) => json is ['"', ..] ? new ExampleValue(json) : null;
}

/// <summary>An error as the example keeps it, its path under the names of the schema.</summary>
internal sealed record ToldError(ObservedError Observed, IReadOnlyList<ExampleValue> Path)
{
    internal string Json() => "{\"message\":" + Observed.Message().Json
        + (Path.Count == 0 ? string.Empty : ",\"path\":[" + string.Join(',', Path.Select(step => step.Json)) + "]")
        + (Observed.Code() is { } code ? ",\"extensions\":{\"code\":" + JsonText.Quoted(code) + "}" : string.Empty) + "}";

    /// <summary>The example with the texts kept of this error traced to the call, a masked message noted to complete.</summary>
    internal Example Traced(Example example, ValuePath place)
    {
        var message = place.Property("message");
        var isMasked = MaskedText.Masks(Observed.Message());
        var traced = example.TracedAs(message, Observed.Message(), isMasked ? ValueOrigin.Masked() : ValueOrigin.Observed());
        var noted = isMasked ? traced.Noted(new ValueNote(message, ValueNote.MaskedValueToComplete)) : traced;
        return Observed.Code() is { } code ? noted.TracedAs(place.Property("extensions").Property("code"), new ExampleValue(JsonText.Quoted(code)), ValueOrigin.Observed()) : noted;
    }
}
