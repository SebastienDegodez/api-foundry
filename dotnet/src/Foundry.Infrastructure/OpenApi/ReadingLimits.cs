namespace Foundry.Infrastructure.OpenApi;

/// <summary>What a contract may weigh before it is refused: a contract is hostile input (§11 Isolation).</summary>
internal static class ReadingLimits
{
    /// <summary>The characters of the text.</summary>
    internal const int Characters = 3 * 1024 * 1024;

    /// <summary>The nesting of mappings and sequences.</summary>
    internal const int Depth = 100;

    /// <summary>The nodes of the text, as the parser meets them.</summary>
    internal const int ParsedNodes = 2_000_000;

    /// <summary>The nodes once every alias is expanded: bounds a document that repeats itself (the billion laughs).</summary>
    internal const int ExpandedNodes = 1_000_000;

    /// <summary>The schemas the reader maps, a reference counted each time it is followed: bounds a document of references that fan out.</summary>
    internal const int MappedSchemas = 200_000;

    /// <summary>The levels of schema inside one another that are mapped; deeper members are left out.</summary>
    internal const int SchemaDepth = 40;

    /// <summary>The levels of references followed one inside another; a reference deeper is kept without members.</summary>
    internal const int NestedReferences = 3;

    /// <summary>The nodes one schema unrolls to once its references are expanded: what the generation walks.</summary>
    internal const int UnrolledSchemaNodes = 100_000;
}
