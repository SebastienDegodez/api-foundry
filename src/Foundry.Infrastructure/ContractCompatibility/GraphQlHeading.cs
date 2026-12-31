namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The name and the version of a GraphQL API, which its schema has no word for: the comment Microcks asks of it,
/// <c># microcksId: films-graph : 1.0.0</c>.
/// </summary>
internal sealed record GraphQlHeading(string Name, string Version)
{
    private const string Announced = "microcksId:";

    /// <summary>The first one of a text; none when it holds none, or not both of its parts.</summary>
    internal static GraphQlHeading? Of(string content)
    {
        foreach (var line in content.AsSpan().EnumerateLines())
        {
            var written = line.Trim();
            if (written.StartsWith('#') && written.TrimStart("# ").StartsWith(Announced, StringComparison.Ordinal))
            {
                return Parts(written.TrimStart("# ")[Announced.Length..].ToString().Split(':', StringSplitOptions.TrimEntries));
            }
        }

        return null;
    }

    private static GraphQlHeading? Parts(string[] parts) => parts is [{ Length: > 0 } name, { Length: > 0 } version, ..] ? new(name, version) : null;
}
