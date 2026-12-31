namespace Foundry.Domain.Catalogue;

/// <summary>A line of what a person sends or receives: a field, or an argument, at the end of its trail.</summary>
public sealed record GraphQlRow(GraphQlTrail Trail, GraphQlField Field)
{
    /// <summary>What a page writes around a line: the names of what it says of it, and their punctuation.</summary>
    private const int Wrapping = 150;

    /// <summary>What a page writes around an argument of a field: its punctuation (<c>"first: Int = 10",</c>).</summary>
    private const int ArgumentWrapping = 8;

    /// <summary>Its name from the start (<c>director.name</c>).</summary>
    public string Name() => Trail.NameOf(Field);

    /// <summary>Whether no field was opened to reach it: an argument of the operation, or a field of the type it gives.</summary>
    internal bool IsOwn() => Trail.Prefix.Length == 0;

    /// <summary>The characters a page writes of it, with the names its type stands for.</summary>
    internal long Weight(GraphQlTypes types)
    {
        var meaning = Field.Meaning();
        return Wrapping + types.WeightOfNames(Field) + Trail.Prefix.Length + WordsOf(Field) + Field.Arguments().Sum(argument => WordsOf(argument) + ArgumentWrapping) + (meaning.Words.Description?.Length ?? 0) + (meaning.Words.Deprecation?.Length ?? 0);
    }

    private static long WordsOf(GraphQlField field) => field.Name().Length + field.Type().Value.Length + (field.Meaning().Default?.Length ?? 0);
}
