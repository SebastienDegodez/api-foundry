using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.Infrastructure.GraphQl;

/// <summary>The default value of an argument as the value a call sends: one element alone stands for a list of it, as GraphQL reads it.</summary>
internal static class GraphQlDefault
{
    /// <summary>The value; none for a null one, which the mock answers with an error.</summary>
    internal static JsonNode? Of(GraphQlTypeName type, string written)
    {
        var value = GraphQlSchemaDescriptions.Json(written);
        return value is not null && type.IsList && value.GetValueKind() is not JsonValueKind.Array ? new JsonArray(value) : value;
    }
}
