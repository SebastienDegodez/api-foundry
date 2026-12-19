using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A value of an example, written as JSON text: a body, a parameter or a part of either.</summary>
public sealed partial record ExampleValue(string Json)
{
    /// <summary>The empty JSON object.</summary>
    internal static ExampleValue EmptyObject => new("{}");

    /// <summary>A JSON string holding that text.</summary>
    internal static ExampleValue OfText(string text) => new(JsonMembers.Quoted(text));

    internal bool IsNumber() => NumberPattern().IsMatch(Json);

    /// <summary>The JSON number as a <see cref="decimal"/>; none for another value or a number it cannot hold exactly (<c>1e40</c>, <c>1e-50</c>).</summary>
    internal decimal? Number() =>
        IsNumber() ? ExactDecimal.Parse(Json, NumberStyles.Float) : null;

    /// <summary>The value as a parameter writes it: the text of a JSON string, else the JSON.</summary>
    public string Plain() => Text();

    /// <summary>Whether it holds, anywhere, a value its sender masked (E2.15).</summary>
    public bool HoldsMaskedValue() => MaskedText.AnyIn(Json);

    internal bool IsText() => Json.Length >= 2 && Json[0] == '"' && Json[^1] == '"';

    /// <summary>The text of a JSON string, as written between its quotes; else the JSON.</summary>
    internal string Text() => IsText() ? Json[1..^1] : Json;

    /// <summary>
    /// This object with the field at <paramref name="path"/> set to <paramref name="value"/>, or removed when there is
    /// none; a missing object on the way is created, a value that is not an object on the way is replaced by one.
    /// </summary>
    internal ExampleValue Replaced(FieldPath path, ExampleValue? value)
    {
        var members = JsonMembers.Of(Json);
        var name = path.Head();
        var rest = path.Tail();
        if (rest.IsRoot())
        {
            return new ExampleValue(value is null ? members.Without(name) : members.With(name, value.Json));
        }

        var member = members.Member(name);
        var child = member is null ? EmptyObject : new ExampleValue(member);
        return new ExampleValue(members.With(name, child.Replaced(rest, value).Json));
    }

    [GeneratedRegex(@"\A-?[0-9]+(\.[0-9]+)?([eE][+-]?[0-9]+)?\z")]
    private static partial Regex NumberPattern();
}
