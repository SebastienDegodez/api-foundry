namespace Foundry.Domain.Design;

/// <summary>
/// Reads a value of a JSON document at a JSON pointer (RFC 6901) over objects, and writes a member name into one:
/// <c>~</c> as <c>~0</c>, <c>/</c> as <c>~1</c>. The empty pointer is the whole document.
/// </summary>
internal static class JsonPointer
{
    private const char Separator = '/';

    /// <summary>The value at the pointer; none when a member on the way is missing or not an object.</summary>
    internal static ExampleValue? At(ExampleValue document, string pointer) =>
        pointer.Split(Separator).Skip(1).Select(Unescaped)
            .Aggregate<string, ExampleValue?>(document, (node, name) => node is null ? null : Member(node, name));

    /// <summary>The pointer of a member of the value at <paramref name="pointer"/>.</summary>
    internal static string Child(string pointer, string name) =>
        pointer + Separator + name.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private static ExampleValue? Member(ExampleValue node, string name) => JsonText.Members(node)?.GetValueOrDefault(name);

    private static string Unescaped(string token) =>
        token.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
}
