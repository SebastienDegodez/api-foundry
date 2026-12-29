using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.AsyncApi;

/// <summary>The address of a server of an AsyncAPI document: its <c>url</c> in the second version, its <c>host</c> in the third.</summary>
internal static partial class ServerLocation
{
    /// <summary>The characters of an address, and of the value of a variable of it, that are read: a longer one leads nowhere.</summary>
    private const int Longest = 2048;

    /// <summary>Its address, each variable replaced by its default value; one without default stays, in braces.</summary>
    internal static string? Of(EventDocument document, JsonNode? server) => (EventDocument.Words(server, "host") ?? EventDocument.Words(server, "url")) is { Length: <= Longest } written
        ? Filled(document, server, written)
        : null;

    /// <summary>The same with the path the third version writes apart from the host.</summary>
    internal static string? WithPath(EventDocument document, JsonNode? server) =>
        Of(document, server) + (EventDocument.Words(server, "host") is not null && EventDocument.Words(server, "pathname") is { Length: <= Longest } path ? Filled(document, server, path) : string.Empty)
            is { Length: > 0 } address ? address : null;

    private static string Filled(EventDocument document, JsonNode? server, string written) => Variable().Replace(written, variable =>
        EventDocument.Words(document.References.Target(EventDocument.Member(EventDocument.Member(server, "variables"), variable.Groups[1].Value)), "default") is { Length: <= Longest } value ? value : variable.Value);

    [GeneratedRegex(@"\{([^{}]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex Variable();
}
