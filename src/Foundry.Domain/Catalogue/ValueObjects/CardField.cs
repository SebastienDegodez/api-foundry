using System.Globalization;

namespace Foundry.Domain.Catalogue;

/// <summary>A place of the card of an agent, as its team finds it in the file (<c>skills[0].name</c>, empty for the whole card), and what is declared there.</summary>
internal sealed record CardField(string Path, CardValue Value)
{
    /// <summary>The field of this name; the last one when the object repeats it, as JSON readers do.</summary>
    internal CardField Field(string name) =>
        Fields().Where(field => field.Name == name).Select(field => field.Field).LastOrDefault() ?? new CardField(PathTo(name), CardValue.Other);

    /// <summary>The elements of a list, in their order; none of anything else.</summary>
    internal IReadOnlyList<CardField> Elements() => Value is CardValue.Items list
        ? [.. list.Values.Select((value, index) => new CardField(Path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]", value))]
        : [];

    /// <summary>The fields of an object, each with its name; none of anything else.</summary>
    internal IReadOnlyList<(string Name, CardField Field)> Fields() => Value is CardValue.Members declared
        ? [.. declared.Fields.Select(member => (member.Name, new CardField(PathTo(member.Name), member.Value)))]
        : [];

    /// <summary>The text declared there; empty when it is none.</summary>
    internal string Text() => Value is CardValue.Text text ? text.Written : string.Empty;

    internal bool IsObject() => Value is CardValue.Members;

    internal bool IsDeclared() => Value != CardValue.Other;

    internal CardFault Expects(CardExpectation expected) => new(Path, expected);

    private string PathTo(string name) => Path.Length == 0 ? name : Path + "." + name;
}
