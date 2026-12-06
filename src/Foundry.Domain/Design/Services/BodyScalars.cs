using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The scalars of one observed JSON body and their field (E4.7), read without library: a string as its text, a number
/// or a boolean as written, <c>null</c> none; the field the member names from the root joined by <c>.</c>, array indexes
/// dropped. Traffic is untrusted (§11 Données): a body over <see cref="BodyReader.Longest"/> characters is not read, nor
/// values nested deeper than <see cref="Deepest"/> levels, nor scalars beyond the first <see cref="Most"/>; a body
/// Foundry cannot read gives none, every failure caught.
/// </summary>
internal static partial class BodyScalars
{
    internal const int Deepest = 16;
    internal const int Most = 1_000;

    /// <summary>The values of this body, in body order.</summary>
    internal static IReadOnlyList<TrafficValue> Of(string body)
    {
        if (body.Length > BodyReader.Longest)
        {
            return [];
        }

        try
        {
            return [.. Scalars("", new ExampleValue(PlainText.Strip(body)), 0).Take(Most).OfType<TrafficValue>()];
        }
        catch (Exception unreadable) when (unreadable is IndexOutOfRangeException or ArgumentException or FormatException or OverflowException or InvalidOperationException)
        {
            return [];
        }
    }

    /// <summary>Each scalar under that value, lazily, none for a scalar that is no value of the traffic.</summary>
    private static IEnumerable<TrafficValue?> Scalars(string field, ExampleValue value, int depth)
    {
        if (depth > Deepest)
        {
            return [];
        }

        if (JsonText.Members(value) is { } members)
        {
            return members.SelectMany(member => Scalars(Joined(field, member.Key), member.Value, depth + 1));
        }

        if (JsonText.Elements(value) is { } elements)
        {
            return elements.SelectMany(element => Scalars(field, element, depth + 1));
        }

        return [Text(value) is { } text ? TrafficValue.Named(field, text) : null];
    }

    private static string Joined(string field, string name) => field.Length == 0 ? name : field + "." + name;

    /// <summary>A string's text, a number or a boolean as written; none for anything else.</summary>
    private static string? Text(ExampleValue value)
    {
        if (value.IsText())
        {
            return JsonStrings.Unquoted(value.Json);
        }

        return Literal().IsMatch(value.Json) ? value.Json : null;
    }

    /// <summary>The expression <c>true|false|-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?</c>, whole, <c>\d</c> ASCII.</summary>
    [GeneratedRegex("^(?:true|false|-?[0-9]+(?:\\.[0-9]+)?(?:[eE][+-]?[0-9]+)?)\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Literal();
}
