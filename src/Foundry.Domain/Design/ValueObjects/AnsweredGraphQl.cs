using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What a server answered a call of GraphQL (E2.3): what it gives under <c>data</c>, its errors, and whether its status is the one the mock serves.</summary>
public sealed record AnsweredGraphQl
{
    private const string Success = "200";

    private AnsweredGraphQl(AnsweredData data, AnswerOutcome outcome)
    {
        Data = data;
        Outcome = outcome;
    }

    private AnsweredData Data { get; }

    private AnswerOutcome Outcome { get; }

    /// <summary>Whether a body is an answer of GraphQL: it always has one of these.</summary>
    internal static bool Is(JsonMembers body) => body.Member("data") is not null || body.Member("errors") is not null;

    /// <summary>None for an answer that is none of GraphQL, nor for one at another status that says no error: nothing tells what it is.</summary>
    internal static AnsweredGraphQl? Of(JsonMembers body, string status)
    {
        var errors = ObservedError.In(body.Member("errors"));
        return Is(body) && (status == Success || errors.Count > 0)
            ? new AnsweredGraphQl(AnsweredData.Of(body.Member("data")), new AnswerOutcome(status == Success, errors))
            : null;
    }

    /// <summary>
    /// What was answered to each of the fields a call asks of the root type, by their names in the answer. An error goes to the field its path starts
    /// from, or to every one without such a path. A field that got neither a value nor an error has no answer.
    /// </summary>
    internal Func<string, FieldAnswer?> To(IReadOnlySet<string> asked)
    {
        var errors = Outcome.Errors.ToLookup(error => error.Detail.Root() is { } root && asked.Contains(root) ? root : string.Empty);
        return name => Answer(Data.Fields.Member(name), [.. errors[name].Concat(errors[string.Empty]).Take(FieldErrors.Most)]);
    }

    private FieldAnswer? Answer(string? value, ValueList<ObservedError> errors) => value is null && errors.Count == 0
        ? null
        : new FieldAnswer(new ExampleValue(value ?? FieldAnswer.Nothing), new FieldOutcome(Outcome.IsServed, errors.Count == 0 ? null : new FieldErrors(errors, Data.Form)));
}

/// <summary>Whether the mock serves the status of an answer, always 200, and the errors it says.</summary>
internal sealed record AnswerOutcome(bool IsServed, IReadOnlyList<ObservedError> Errors);

/// <summary>What is under <c>data</c>: each field of the root type, when the server gives them.</summary>
internal sealed record AnsweredData(JsonMembers Fields, DataForm Form)
{
    internal static AnsweredData Of(string? json)
    {
        var fields = JsonMembers.Of(json ?? string.Empty);
        return new AnsweredData(fields, Told(json));
    }

    private static DataForm Told(string? json) => json switch
    {
        null => DataForm.Absent,
        ['{', ..] => DataForm.Given,
        _ => DataForm.Null,
    };
}

/// <summary>How an answer gives its <c>data</c>: a server that failed gives <c>null</c>, or nothing.</summary>
internal enum DataForm
{
    Given,
    Null,
    Absent,
}

/// <summary>What one field of the root type was answered, and how.</summary>
internal sealed record FieldAnswer(ExampleValue Value, FieldOutcome Outcome)
{
    internal const string Nothing = "null";

    /// <summary>Whether the errors took the place of the answer: what the schema requires of it is then owed by no one.</summary>
    internal bool IsRefused() => Outcome.Errors is not null && Value.Json == Nothing;
}

/// <summary>Whether the mock serves the status observed, and the errors of the field, when it has some.</summary>
internal sealed record FieldOutcome(bool IsServed, FieldErrors? Errors);
