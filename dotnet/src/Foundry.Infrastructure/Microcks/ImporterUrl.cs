using System.Globalization;
using System.Text;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// An importer's repository URL read as Java's <c>URI</c> reads it, which the forge rules depend on: the host, the port,
/// and the raw path normalized as the forge resolves it when Microcks fetches the file. Refused with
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

    public static ImporterUrl Parse(string text)
    {
        Check(text);
        var rest = text;
        var scheme = SchemeOf(rest);
        rest = scheme is null ? rest : rest[(scheme.Length + 1)..];
        var end = rest.IndexOfAny(['?', '#']);
        var hierarchy = end < 0 ? rest : rest[..end];
        if (!hierarchy.StartsWith("//", StringComparison.Ordinal))
        {
            return new ImporterUrl(scheme, null, -1, Normalized(hierarchy));
        }
        var slash = hierarchy.IndexOf('/', 2);
        var authority = slash < 0 ? hierarchy[2..] : hierarchy[2..slash];
        var (host, port) = Server(authority);
        return new ImporterUrl(scheme, host, port, Normalized(slash < 0 ? string.Empty : hierarchy[slash..]));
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
            var broken = character <= ' ' || char.IsControl(character) || char.IsWhiteSpace(character) || Illegal.Contains(character, StringComparison.Ordinal)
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

    private static (string? Host, int Port) Server(string authority)
    {
        var server = authority[(authority.LastIndexOf('@') + 1)..];
        var colon = server.LastIndexOf(':');
        var named = colon >= 0 && !server.EndsWith(']');
        var host = named ? server[..colon] : server;
        var port = named ? server[(colon + 1)..] : string.Empty;
        var valid = host.Length != 0 && host.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' || (host.StartsWith('[') && character is '[' or ']' or ':'));
        var numbered = port.Length == 0 || port.All(char.IsAsciiDigit);
        return valid && numbered ? (host, port.Length == 0 ? -1 : int.Parse(port, CultureInfo.InvariantCulture)) : (null, -1);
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
