namespace Foundry.Infrastructure.ContractAudits;

/// <summary>The local JSON pointer of a path of keys, as a <c>$ref</c> writes it: <c>#/paths/~1claims/post</c>.</summary>
internal static class JsonPointer
{
    private const string Root = "#";

    public static string Of(IEnumerable<string> path) => path.Aggregate(Root, Then);

    /// <summary>The pointer of the path and of everything that holds it, the outermost first.</summary>
    public static IEnumerable<string> Enclosing(IEnumerable<string> path)
    {
        var pointer = Root;
        foreach (var key in path)
        {
            pointer = Then(pointer, key);
            yield return pointer;
        }
    }

    /// <summary>The pointer of this key under the node at this pointer.</summary>
    public static string Then(string pointer, string key) =>
        pointer + "/" + key.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
}
