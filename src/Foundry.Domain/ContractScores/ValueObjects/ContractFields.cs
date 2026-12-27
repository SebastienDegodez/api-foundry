namespace Foundry.Domain.ContractScores;

/// <summary>A field or a parameter of a contract: its words, and its schema.</summary>
public sealed record ContractField(FieldWording Wording, FieldSchema Schema);

/// <summary>The words of a field: its name (<c>claimId</c>), and whether the contract describes it.</summary>
public sealed record FieldWording(FieldName Name, bool Described);

/// <summary>The name of a field or of a parameter, as the contract writes it.</summary>
public sealed record FieldName(string Written)
{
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
/// The fields and the parameters a contract declares, each where it is declared, a shared one once; and how many of its JSON
/// contents declare no schema, so that nobody knows their fields.
/// </summary>
public sealed record ContractFields(IReadOnlyList<ContractField> All, int HiddenContents = 0)
{
    /// <summary>Those the contract describes.</summary>
    internal Share Described() => Share.Of(All, field => field.Wording.Described);

    /// <summary>Whether their names all join their words the same way; nothing to judge in names of one word.</summary>
    internal Share NamedAlike()
    {
        var styles = All.Select(field => field.Wording.Name.Style()).OfType<NameStyle>().ToHashSet();
        return new Share(styles.Count == 1 ? 1 : 0, Math.Min(styles.Count, 1));
    }

    /// <summary>
    /// Those whose schema tells the permitted values, out of them all and of the contents without schema: a contract that hides
    /// its fields never scores better than one that shows them.
    /// </summary>
    internal Share Precise() => Share.Of(All, field => field.Schema.IsPrecise()).WithUnmet(HiddenContents);
}
