namespace Foundry.Domain.Design;

/// <summary>
/// The text of a string field, first match wins as the v1 table of PRD §9 lists them: its declared pattern, its
/// format, its name.
/// </summary>
internal sealed class TextValues
{
    private readonly FormattedValues formatted;
    private readonly NamedValues named;

    internal TextValues(ValueLanguage language)
    {
        formatted = new FormattedValues(language.Names);
        named = new NamedValues(language);
    }

    internal string? ValueOf(ValueField field, IDraws draws)
    {
        var schema = field.Schema;
        return (schema.Pattern is { } pattern ? PatternValues.Matching(pattern, draws) : null)
            ?? formatted.ValueOf(schema.Format, field.NormalizedName(), draws)
            ?? named.ValueOf(field.NormalizedName(), draws);
    }
}
