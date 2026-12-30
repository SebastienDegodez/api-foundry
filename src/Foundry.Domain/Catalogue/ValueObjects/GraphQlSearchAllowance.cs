namespace Foundry.Domain.Catalogue;

/// <summary>The names the operations of a GraphQL API may still be found by, and their characters: a short schema may write few names, each very long.</summary>
internal sealed class GraphQlSearchAllowance
{
    /// <summary>The arguments and the fields the operations of an API are found by at most.</summary>
    internal const int MostNames = 50_000;

    /// <summary>The characters of these names and of their types at most.</summary>
    internal const int MostCharacters = 1_000_000;

    private int names = MostNames;
    private int characters = MostCharacters;

    /// <summary>Takes the name of this line and that of its type; refused, and nothing taken, when they no longer fit.</summary>
    internal bool Takes(GraphQlRow row)
    {
        var weight = row.Name().Length + row.Field.Type().Value.Length;
        if (names == 0 || weight > characters)
        {
            return false;
        }

        names--;
        characters -= weight;
        return true;
    }
}
