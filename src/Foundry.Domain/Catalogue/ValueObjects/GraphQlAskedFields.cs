namespace Foundry.Domain.Catalogue;

/// <summary>The fields a call may ask of each type, found once per type: many fields give the same type, and each may take many arguments.</summary>
internal sealed class GraphQlAskedFields
{
    /// <summary>The first fields of a type a call considers: a type of thousands is not read whole.</summary>
    private const int Considered = 200;

    private readonly Dictionary<string, List<GraphQlField>> asked = new(StringComparer.Ordinal);

    /// <summary>Those of this type, neither deprecated nor in need of an argument.</summary>
    internal List<GraphQlField> Of(GraphQlType type)
    {
        if (!asked.TryGetValue(type.Name(), out var fields))
        {
            fields = [.. type.Fields().Take(Considered).Where(field => !field.IsDeprecated() && field.IsAskedByItsName())];
            asked[type.Name()] = fields;
        }

        return fields;
    }
}
