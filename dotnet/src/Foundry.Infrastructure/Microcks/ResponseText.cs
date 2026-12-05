using System.Text;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The text of an answer as Java's <c>BodyHandlers.ofString()</c> reads it: in the charset of the <c>Content-Type</c> (UTF-8
/// when there is none or Java does not know it), a malformed byte becoming U+FFFD.
/// </summary>
internal static class ResponseText
{
    public static string Of(byte[] body, string? contentType) => Charset(contentType).GetString(body);

    private static Encoding Charset(string? contentType)
    {
        var named = Named(contentType);
        try
        {
            return named is null ? Utf8() : Encoding.GetEncoding(named, EncoderFallback.ReplacementFallback, new DecoderReplacementFallback("�"));
        }
        catch (ArgumentException)
        {
            return Utf8();
        }
    }

    private static UTF8Encoding Utf8() => new(false, false);

    /// <summary>The <c>charset</c> parameter after the first <c>;</c>, quotes dropped.</summary>
    private static string? Named(string? contentType)
    {
        var semicolon = contentType?.IndexOf(';') ?? -1;
        if (contentType is null || semicolon < 0)
        {
            return null;
        }
        foreach (var parameter in contentType[(semicolon + 1)..].Split(';', ','))
        {
            var equals = parameter.IndexOf('=');
            if (equals > 0 && parameter[..equals].Trim().Equals("charset", StringComparison.OrdinalIgnoreCase))
            {
                var value = parameter[(equals + 1)..].Trim().Trim('"');
                return value.Length == 0 ? null : value;
            }
        }
        return null;
    }
}
