namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Whether only the API writes a property (E1.18), so no request sends it: its schema says <c>readOnly: true</c>, itself,
/// in the schema its <c>$ref</c> names or in a member of its <c>allOf</c>.
/// </summary>
internal sealed class ReadOnlySchemas(LocalReferences references)
{
    private readonly SchemaSearch search = new(
        schema => Nodes.Scalar(Nodes.Value(schema, "readOnly")) == "true",
        schema => [references.Target(schema), .. Nodes.Items(Nodes.Value(schema, "allOf"))]);

    public bool Hold(YamlNode property) => search.Finds(property);
}
