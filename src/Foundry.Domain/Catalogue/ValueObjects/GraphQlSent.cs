namespace Foundry.Domain.Catalogue;

/// <summary>What a person sends to call a GraphQL operation: its arguments, and the input types these name without opening them.</summary>
public sealed record GraphQlSent(GraphQlRows Arguments, GraphQlTypeReadings Beside)
{
    internal static GraphQlSent Of(GraphQlTypes types, GraphQlField operation)
    {
        var arguments = GraphQlRows.Of(types, operation.Arguments(), null);
        return new(arguments, GraphQlTypeReadings.Beside(types, arguments));
    }
}
