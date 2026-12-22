using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The type of a field as the contract declares it (FR-501): its kind, and the values the contract admits. It turns the text
/// a person types into the value the request carries, or refuses it with <see cref="CallArgumentRefusedException"/>: no
/// rule is Foundry's own.
/// </summary>
public sealed record CallableType(CallableKind Kind, CallableValues Admitted)
{
    /// <summary>The value these texts give the field of that name: one text, or one per item for an array of plain values.</summary>
    internal CallValue ValueOf(string field, ValueList<string> texts)
    {
        if (Kind.IsListOfPlainValues())
        {
            return new CallList([.. texts.Select(text => Kind.OfItems().Read(field, text))]);
        }
        if (texts.Count > 1)
        {
            throw new CallArgumentRefusedException(CallArgumentFlaw.Repeated, "--" + field);
        }
        Admitted.Require(field, texts[0]);
        return Kind.Read(field, texts[0]);
    }
}

/// <summary>
/// The kind of a field (<c>string</c>, <c>integer</c>, <c>number</c>, <c>boolean</c>, <c>array</c>, <c>object</c>; a text
/// when the contract gives none), and the kind of its items for an array.
/// </summary>
public sealed record CallableKind(string? Name, string? Items)
{
    private const string List = "array";
    private const string Structure = "object";
    private const string Whole = "integer";
    private const string Decimal = "number";
    private const string Truth = "boolean";

    /// <summary>Whether it is an array whose items are typed one by one (<c>--tags a --tags b</c>).</summary>
    internal bool IsListOfPlainValues() => Name == List && Items is not (null or List or Structure);

    internal CallableKind OfItems() => new(Items, null);

    /// <summary>The value this text is, of this kind; an object, or an array of objects, is typed whole, as JSON.</summary>
    internal CallValue Read(string field, string text) => Name switch
    {
        Whole => Number(field, text, NumberStyles.AllowLeadingSign),
        Decimal => Number(field, text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint),
        Truth => text is "true" or "false" ? new CallLiteral(text) : throw NotOfKind(field, Truth),
        List or Structure => new CallLiteral(text),
        _ => new CallText(text),
    };

    private CallLiteral Number(string field, string text, NumberStyles style) =>
        decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var number)
            ? new CallLiteral(number.ToString(CultureInfo.InvariantCulture))
            : throw NotOfKind(field, Name!);

    private static CallArgumentRefusedException NotOfKind(string field, string kind) => new(CallArgumentFlaw.NotOfKind, "--" + field, kind);
}
