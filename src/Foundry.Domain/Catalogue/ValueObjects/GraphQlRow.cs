namespace Foundry.Domain.Catalogue;

/// <summary>A line of what a person sends or receives: a field, or an argument, at the end of its trail.</summary>
public sealed record GraphQlRow(GraphQlTrail Trail, GraphQlField Field)
{
    /// <summary>Its name from the start (<c>director.name</c>).</summary>
    public string Name() => Trail.NameOf(Field);

    /// <summary>The characters a page writes of it, with the names its type stands for.</summary>
    internal long Weight(GraphQlTypes types)
    {
        var meaning = Field.Meaning();
        return types.WeightOfNames(Field) + Trail.Prefix.Length + WordsOf(Field) + Field.Arguments().Sum(WordsOf) + (meaning.Words.Description?.Length ?? 0) + (meaning.Words.Deprecation?.Length ?? 0);
    }

    private static long WordsOf(GraphQlField field) => field.Name().Length + field.Type().Value.Length + (field.Meaning().Default?.Length ?? 0);
}
