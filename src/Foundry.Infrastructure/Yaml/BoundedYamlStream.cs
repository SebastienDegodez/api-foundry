using Foundry.Infrastructure.OpenApi;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Yaml;

/// <summary>
/// A stream that loads as deep as the reading limits allow, and no deeper: YamlDotNet's own depth limit counts the document
/// as one level, so it sits one above <see cref="ReadingLimits.Depth"/>. The guard before it stays the one that refuses.
/// </summary>
internal static class BoundedYamlStream
{
    internal static YamlStream Create() => new() { MaxDepth = ReadingLimits.Depth + 1 };
}
