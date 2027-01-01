using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The errors of one field of the root type, as the server gave them (E2.16), and what it gave under <c>data</c> beside them.</summary>
internal sealed record FieldErrors(ValueList<ObservedError> Errors, DataForm Data)
{
    /// <summary>The most errors an example keeps: no person reads more.</summary>
    internal const int Most = 20;

    /// <summary>The class of the answer: its codes, each between its quotes, whatever their order and how many times each; the same for all those without a code.</summary>
    internal FieldPartition Partition() => new("errors " + string.Concat(Errors.Select(error => error.Detail.Code?.Json).OfType<string>().Distinct().Order(StringComparer.Ordinal)));

    /// <summary>The example with these errors, each path under the names of the schema: what the mock gives back, whatever the aliases of the client.</summary>
    internal Example Told(Example example, SelectedField asked)
    {
        var told = Errors.Select(error => new ToldError(error, asked.Named(error.Detail.Path))).ToList();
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

/// <summary>An error of an observed answer, of which only this is read: its message, and what tells its place and its code.</summary>
internal sealed record ObservedError(ExampleValue Message, ErrorDetail Detail)
{
    /// <summary>The errors of a JSON array, each an object with a text as message, what every client reads; what is none is left aside.</summary>
    internal static IReadOnlyList<ObservedError> In(string? json) =>
        [.. (json is null ? null : JsonText.Elements(new ExampleValue(json)))?.Select(error => JsonMembers.Of(error.Json)).Select(Read).OfType<ObservedError>() ?? []];

    private static ObservedError? Read(JsonMembers members) => members.Member("message") is ['"', ..] message
        ? new ObservedError(new ExampleValue(message), ErrorDetail.Of(members))
        : null;
}

/// <summary>Where an error comes from, by the names of the answer, and its code; neither when the server does not say it.</summary>
internal sealed record ErrorDetail(ValueList<ExampleValue> Path, ExampleValue? Code)
{
    /// <summary>A longer text is no code.</summary>
    internal const int LongestCode = 100;

    internal static ErrorDetail Of(JsonMembers error) => new(
        [.. JsonText.Elements(new ExampleValue(error.Member("path") ?? FieldAnswer.Nothing)) ?? []],
        CodeOf(JsonMembers.Of(error.Member("extensions") ?? string.Empty).Member("code")));

    /// <summary>The name, in the answer, of the field of the root type it comes from.</summary>
    internal string? Root() => Path is [var first, ..] && first.IsText() ? first.Text() : null;

    /// <summary>The same code whatever the escapes the server writes it with.</summary>
    private static ExampleValue? CodeOf(string? json) => json is ['"', ..] && JsonStrings.Unquoted(json) is { Length: > 0 and <= LongestCode } code
        ? new ExampleValue(JsonText.Quoted(code))
        : null;
}

/// <summary>An error as the example keeps it, its path under the names of the schema.</summary>
internal sealed record ToldError(ObservedError Observed, IReadOnlyList<ExampleValue> Path)
{
    internal string Json() => "{\"message\":" + Observed.Message.Json
        + (Path.Count == 0 ? string.Empty : ",\"path\":[" + string.Join(',', Path.Select(step => step.Json)) + "]")
        + (Observed.Detail.Code is { } code ? ",\"extensions\":{\"code\":" + code.Json + "}" : string.Empty) + "}";

    /// <summary>The example with the texts kept of this error traced to the call, a masked message noted to complete, a text Microcks would evaluate noted too.</summary>
    internal Example Traced(Example example, ValuePath place)
    {
        var message = place.Property("message");
        var isMasked = MaskedText.Masks(Observed.Message);
        var traced = example.TracedAs(message, Observed.Message, isMasked ? ValueOrigin.Masked() : ValueOrigin.Observed());
        var noted = isMasked ? traced.Noted(new ValueNote(message, ValueNote.MaskedValueToComplete)) : traced;
        var told = Observed.Detail.Code is { } code ? noted.TracedAs(place.Property("extensions").Property("code"), code, ValueOrigin.Observed()) : noted;
        return TemplateMembers.Of(new ExampleValue(Json()), place).Aggregate(told, (error, path) => error.Noted(new ValueNote(path, ValueNote.ObservedTemplate)));
    }
}
