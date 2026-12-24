using System.Globalization;
using System.Text;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// An importer's repository URL read by the rules of RFC 2396, which the forge rules depend on: the host, the port, and
/// the raw path normalized as the forge resolves it when Microcks fetches the file. Refused with
/// <see cref="ArgumentException"/> when it is not a URI (a space, a character no URI holds, a broken percent escape).
/// </summary>
internal sealed class ImporterUrl
{
    private const string Illegal = "\"<>\\^`{|}";

    private ImporterUrl(string? scheme, string? host, int port, string path)
    {
        Scheme = scheme;
        Host = host;
        Port = port;
        Path = path;
    }

    public string? Scheme { get; }

    public string? Host { get; }

    /// <summary>The port written, -1 when none.</summary>
    public int Port { get; }

    /// <summary>The raw path, dot segments resolved as far as they can be.</summary>
    public string Path { get; }

    /// <summary>The query, without its <c>?</c>; empty when none.</summary>
    private string Query { get; init; } = string.Empty;

    /// <summary>The value of this parameter of the query, percent-decoded; none when absent or empty.</summary>
    public string? Parameter(string name) =>
        Query.Split('&').Where(pair => pair.StartsWith(name + "=", StringComparison.Ordinal)).Select(pair => Decode(pair[(name.Length + 1)..])).FirstOrDefault(value => value.Length > 0);

    public static ImporterUrl Parse(string text)
    {
        Check(text);
        var fragment = text.IndexOf('#');
        if (fragment >= 0 && text.IndexOf('#', fragment + 1) >= 0)
        {
            throw new ArgumentException("Illegal character in the fragment of the URL");
        }
        var rest = fragment < 0 ? text : text[..fragment];
        var scheme = SchemeOf(rest);
        rest = scheme is null ? rest : rest[(scheme.Length + 1)..];
        var query = rest.IndexOf('?');
        var hierarchy = query < 0 ? rest : rest[..query];
        if (!hierarchy.StartsWith("//", StringComparison.Ordinal))
        {
            // An opaque URI (a scheme, no slash) holds any URI character; a path holds no bracket.
            CheckPath(hierarchy, opaque: scheme is not null && !hierarchy.StartsWith('/'));
            return new ImporterUrl(scheme, null, -1, Normalized(hierarchy)) { Query = query < 0 ? string.Empty : rest[(query + 1)..] };
        }
        var slash = hierarchy.IndexOf('/', 2);
        var authority = slash < 0 ? hierarchy[2..] : hierarchy[2..slash];
        var path = slash < 0 ? string.Empty : hierarchy[slash..];
        CheckPath(path, opaque: false);
        var (host, port) = Server(authority);
        return new ImporterUrl(scheme, host, port, Normalized(path)) { Query = query < 0 ? string.Empty : rest[(query + 1)..] };
    }

    /// <summary>The host in lower case, <c>www.github.com</c> read as <c>github.com</c>.</summary>
    public string HostName()
    {
        var host = (Host ?? "null").ToLowerInvariant();
        return host.StartsWith("www.", StringComparison.Ordinal) ? host["www.".Length..] : host;
    }

    /// <summary>The port, the scheme's default when none is written (443 for https).</summary>
    public int EffectivePort() => Port >= 0 ? Port : string.Equals(Scheme, "http", StringComparison.OrdinalIgnoreCase) ? 80 : 443;

    /// <summary>The path with its escapes decoded, a trailing slash dropped.</summary>
    public string DecodedPath()
    {
        var decoded = Decode(Path);
        return decoded.EndsWith('/') ? decoded[..^1] : decoded;
    }

    /// <summary>
    /// The segments of the path, each percent-decoded apart; refused with <see cref="ArgumentException"/> when one is
    /// <c>.</c> or <c>..</c>, or steps out of its place.
    /// </summary>
    public IReadOnlyList<string> Segments()
    {
        var segments = Path.Split('/').Where(segment => segment.Length != 0).Select(segment => Decode(segment.Replace("+", "%2B", StringComparison.Ordinal))).ToList();
        return segments.Any(Unsafe) ? throw new ArgumentException("a dot segment or a separator in the path") : segments;
    }

    /// <summary>The segments after this base, when they start with it and go further.</summary>
    public static IReadOnlyList<string>? Under(IReadOnlyList<string> segments, IReadOnlyList<string> basis) =>
        segments.Count > basis.Count && segments.Take(basis.Count).SequenceEqual(basis) ? [.. segments.Skip(basis.Count)] : null;

    /// <summary>
    /// A segment a server could read as a step out of its place: <c>.</c>, anything starting with <c>..</c>
    /// (<c>..;</c>, <c>..\</c>), or holding a decoded <c>/</c> or <c>\</c>.
    /// </summary>
    private static bool Unsafe(string segment) =>
        segment == "." || segment.StartsWith("..", StringComparison.Ordinal) || segment.Contains('/', StringComparison.Ordinal) || segment.Contains('\\', StringComparison.Ordinal);

    private static void Check(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            var broken = character <= ' ' || char.IsControl(character) || char.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator || Illegal.Contains(character, StringComparison.Ordinal)
                || (character == '%' && !(index + 2 < text.Length && Uri.IsHexDigit(text[index + 1]) && Uri.IsHexDigit(text[index + 2])));
            if (broken)
            {
                throw new ArgumentException("Illegal character in the URL at index " + index.ToString(CultureInfo.InvariantCulture));
            }
        }
    }

    private static string? SchemeOf(string text)
    {
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var named = colon > 0 && char.IsAsciiLetter(text[0]) && text[..colon].All(character => char.IsAsciiLetterOrDigit(character) || character is '+' or '-' or '.');
        return named ? text[..colon] : null;
    }

    /// <summary>
    /// The host and port of an authority, read as a server-based one; one that is not (a host name refused, a port that
    /// is not an <c>int</c>, a second <c>@</c>) has no host, unless it holds a bracket, which no other kind of
    /// authority accepts: the URL is then not a URI.
    /// </summary>
    private static (string? Host, int Port) Server(string authority)
    {
        if (ServerOf(authority) is { } server)
        {
            return server;
        }
        return authority.AsSpan().ContainsAny('[', ']') ? throw new ArgumentException("Illegal character in the authority of the URL") : (null, -1);
    }

    private static (string Host, int Port)? ServerOf(string authority)
    {
        var at = authority.IndexOf('@');
        var userInfo = at < 0 ? string.Empty : authority[..at];
        var server = authority[(at + 1)..];
        if (!userInfo.All(character => IsUnreserved(character) || character is '%' or ';' or ':' or '&' or '=' or '+' or '$' or ','))
        {
            return null;
        }
        var colon = server.StartsWith('[') ? server.IndexOf(']') + 1 : server.IndexOf(':') is var first and >= 0 ? first : server.Length;
        var host = server[..colon];
        var port = server[colon..];
        var named = port.Length > 0 && port[0] == ':' ? port[1..] : port;
        var valid = host.StartsWith('[') ? Literal(host) : Address(host) || Hostname(host);
        var numbered = (port.Length == 0 || port[0] == ':') && named.All(char.IsAsciiDigit);
        if (!valid || !numbered)
        {
            return null;
        }
        return named.Length == 0 ? (host, -1) : int.TryParse(named, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? (host, number) : null;
    }

    private static bool Literal(string host) =>
        host.Length > 2 && host.EndsWith(']') && System.Net.IPAddress.TryParse(host[1..^1].Split('%')[0], out var address) && address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6;

    private static bool Address(string host)
    {
        var parts = host.Split('.');
        return parts.Length == 4 && parts.All(part => part.Length is >= 1 and <= 3 && part.All(char.IsAsciiDigit) && int.Parse(part, CultureInfo.InvariantCulture) <= 255);
    }

    /// <summary>A host name: labels of letters, digits and inner dashes, the last one starting with a letter when there are several.</summary>
    private static bool Hostname(string host)
    {
        var position = 0;
        var last = -1;
        while (position < host.Length && char.IsAsciiLetterOrDigit(host[position]))
        {
            last = position;
            while (position < host.Length && char.IsAsciiLetterOrDigit(host[position]))
            {
                position++;
            }
            var labelEnd = position;
            while (position < host.Length && (char.IsAsciiLetterOrDigit(host[position]) || host[position] == '-'))
            {
                position++;
            }
            if (position > labelEnd && host[position - 1] == '-')
            {
                return false;
            }
            if (position >= host.Length || host[position] != '.')
            {
                break;
            }
            position++;
        }
        return position >= host.Length && last >= 0 && (last == 0 || char.IsAsciiLetter(host[last]));
    }

    private static bool IsUnreserved(char character) => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.' or '!' or '~' or '*' or '\'' or '(' or ')';

    /// <summary>A path holds no bracket: only a host does.</summary>
    private static void CheckPath(string path, bool opaque)
    {
        if (!opaque && path.AsSpan().ContainsAny('[', ']'))
        {
            throw new ArgumentException("Illegal character in the path of the URL");
        }
    }

    /// <summary>The path without its <c>.</c> segments, each <c>..</c> taking the segment before it; a leading <c>..</c> stays.</summary>
    private static string Normalized(string path)
    {
        var kept = new List<string>();
        foreach (var segment in path.Split('/').Where(segment => segment.Length != 0 && segment != "."))
        {
            if (segment == ".." && kept.Count != 0 && kept[^1] != "..")
            {
                kept.RemoveAt(kept.Count - 1);
                continue;
            }
            kept.Add(segment);
        }
        var closing = path.EndsWith("/.", StringComparison.Ordinal) || path.EndsWith("/..", StringComparison.Ordinal) || path.EndsWith('/');
        var joined = string.Join('/', kept);
        var prefix = path.StartsWith('/') ? "/" : string.Empty;
        return prefix + joined + (closing && kept.Count != 0 ? "/" : string.Empty);
    }

    /// <summary>Percent escapes read as UTF-8; refused with <see cref="ArgumentException"/> when one is broken.</summary>
    private static string Decode(string text)
    {
        var bytes = new List<byte>();
        var index = 0;
        while (index < text.Length)
        {
            var next = text.IndexOf('%', index);
            var literal = next < 0 ? text[index..] : text[index..next];
            bytes.AddRange(Encoding.UTF8.GetBytes(literal));
            index += literal.Length;
            if (next >= 0)
            {
                bytes.Add(Escaped(text, next));
                index += 3;
            }
        }
        return Encoding.UTF8.GetString([.. bytes]);
    }

    private static byte Escaped(string text, int percent) =>
        percent + 2 < text.Length && Uri.IsHexDigit(text[percent + 1]) && Uri.IsHexDigit(text[percent + 2])
            ? Convert.ToByte(text.Substring(percent + 1, 2), 16)
            : throw new ArgumentException("A broken percent escape");
}
