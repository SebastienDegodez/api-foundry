namespace Foundry.Domain.Design;

/// <summary>Short-hands to build the nodes of a generated document.</summary>
internal static class Documents
{
    internal static DocumentMapping Mapping(string key, IDocumentNode value) =>
        new(new OrderedDictionary<string, IDocumentNode> { [key] = value });

    internal static DocumentMapping Mapping(string firstKey, IDocumentNode firstValue, string secondKey, IDocumentNode secondValue) =>
        new(new OrderedDictionary<string, IDocumentNode> { [firstKey] = firstValue, [secondKey] = secondValue });

    internal static DocumentText Text(string value) => new(value);
}
