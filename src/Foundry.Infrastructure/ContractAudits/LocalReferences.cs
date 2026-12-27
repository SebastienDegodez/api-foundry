namespace Foundry.Infrastructure.ContractAudits;

/// <summary>What the local <c>$ref</c> of a document point to.</summary>
internal sealed class LocalReferences(YamlMapping root)
{
    /// <summary>The mapping this one names by its <c>$ref</c>; none without reference, for a pointer outside the document or to nothing.</summary>
    public YamlMapping? Target(YamlMapping mapping) =>
        Nodes.Scalar(Nodes.Value(mapping, "$ref")) is { } pointer && pointer.StartsWith("#/", StringComparison.Ordinal) ? Pointed(pointer) : null;

    private YamlMapping? Pointed(string pointer)
    {
        YamlNode? node = root;
        foreach (var token in pointer[2..].Split('/'))
        {
            var key = token.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            node = Nodes.Mapping(node) is { } mapping ? Nodes.Value(mapping, key) : null;
        }
        return Nodes.Mapping(node);
    }
}
