using System.Text.RegularExpressions;

namespace Foundry.Domain.ContractScores.Contract;

/// <summary>A field or a parameter of a contract: its words, and its schema.</summary>
public sealed record ContractField(FieldWording Wording, FieldSchema Schema) : IPlaced
{
    public ContractPlace Place => Wording.Name.Place;

    /// <summary>Whether it holds a date written as a text: its format says so, or else its name.</summary>
    internal bool IsADate() => Schema.Keywords.Type.IsADate() || (Schema.Keywords.Type.IsAText() && Wording.Name.SaysADate());
}

/// <summary>The words of a field: its name (<c>claimId</c>), and whether the contract describes it.</summary>
public sealed record FieldWording(FieldName Name, bool Described);

/// <summary>The name of a field or of a parameter, as the contract writes it, and its place.</summary>
public sealed partial record FieldName(string Written, ContractPlace Place)
{
    private static readonly string[] Dates = ["date", "datetime", "timestamp"];

    /// <summary>What a date may be followed by without the field being one: <c>dateFormat</c>.</summary>
    private static readonly string[] AboutDates = ["format", "pattern", "range", "type"];

    /// <summary>
    /// Whether one of its whole words says that it is a date: the last one (<c>birth_date</c>, <c>createdAt</c>), or the first
    /// one (<c>dateOfBirth</c>), never a part of a word (<c>update</c>).
    /// </summary>
    internal bool SaysADate()
    {
        var words = Words().Matches(Written).Select(word => word.Value.ToLowerInvariant()).ToList();
        return words switch
        {
            [] => false,
            [.., var last] when AboutDates.Contains(last) => false,
            [_, .., "at"] or [.., "date", "time"] => true,
            _ => Dates.Contains(words[0]) || Dates.Contains(words[^1]),
        };
    }

    [GeneratedRegex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+")]
    private static partial Regex Words();

    /// <summary>How it joins its words; none for a name of one word in small letters, which every way of writing gives.</summary>
    internal NameStyle? Style()
    {
        var name = string.Concat(Written.SkipWhile(letter => !char.IsLetter(letter)));
        return name switch
        {
            _ when name.Contains('_') => NameStyle.Snake,
            _ when name.Contains('-') => NameStyle.Kebab,
            _ when !name.Any(char.IsUpper) => null,
            _ => char.IsUpper(name[0]) ? NameStyle.Pascal : NameStyle.Camel,
        };
    }
}

/// <summary>A way to join the words of a name: <c>claim_id</c>, <c>claim-id</c>, <c>ClaimId</c>, <c>claimId</c>.</summary>
internal enum NameStyle
{
    Snake,
    Kebab,
    Pascal,
    Camel,
}

/// <summary>
/// The fields and the parameters a contract declares, each where it is declared, a shared one once; and the JSON
/// contents that declare no schema, so that nobody knows their fields.
/// </summary>
public sealed record ContractFields(IReadOnlyList<ContractField> All, IReadOnlyList<ContractPlace> HiddenContents)
{
    /// <summary>Those the contract describes.</summary>
    internal Judgement Described() => Judgement.Of(All, field => field.Wording.Described);

    /// <summary>Whether their names all join their words the same way; nothing to judge in names of one word.</summary>
    internal Judgement NamedAlike()
    {
        var styles = All.Where(field => field.Wording.Name.Style() is not null).GroupBy(field => field.Wording.Name.Style()).OrderByDescending(style => style.Count()).ToList();
        return styles.Count == 0
            ? Judgement.Nothing
            : new Judgement(new Share(styles.Count == 1 ? 1 : 0, 1), [.. styles.Skip(1).SelectMany(style => style).Select(field => field.Place)]);
    }

    /// <summary>The dates, and those whose schema tells how they are written.</summary>
    internal Judgement Dated() => Judgement.Of([.. All.Where(field => field.IsADate())], field => field.Schema.TellsItsForm());

    /// <summary>
    /// Those whose schema tells the permitted values, out of them all and of the contents without schema: a contract that hides
    /// its fields never scores better than one that shows them.
    /// </summary>
    internal Judgement Precise() => Judgement.Of(All, field => field.Schema.IsPrecise()).WithUnmet(HiddenContents);
}
