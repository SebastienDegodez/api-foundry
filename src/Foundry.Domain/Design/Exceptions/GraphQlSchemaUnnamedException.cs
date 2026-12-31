namespace Foundry.Domain.Design;

/// <summary>Refusal of a GraphQL schema that does not say the name and the version of its API: Microcks reads them in a comment, <c># microcksId: films-graph : 1.0.0</c>.</summary>
public sealed class GraphQlSchemaUnnamedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "GraphQlSchemaUnnamed";
}
