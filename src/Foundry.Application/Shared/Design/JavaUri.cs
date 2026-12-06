using System.Globalization;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// The URL of a HAR request as <c>new java.net.URI(text)</c> reads it (JDK 21, RFC 2396 with its documented deviations),
/// the parser ported as it is: <see cref="Uri"/> escapes, normalises and accepts what it refuses (a space, <c>{</c>, a bad
/// <c>%</c> escape) and reads an underscore host that Java leaves registry-based (no host). Copied from the HAR import reader of Infrastructure, which Application cannot reference. Only what the readers need is
/// kept: the scheme, the host, the raw path and the raw query.
/// </summary>
internal sealed class JavaUri
{
    // Character-class masks of java.net.URI, copied with their values.
    private const long LDigit = 0x3FF000000000000L;
    private const long HUpAlpha = 0x7FFFFFEL;
    private const long HLowAlpha = 0x7FFFFFE00000000L;
    private const long LAlpha = 0L;
    private const long HAlpha = HLowAlpha | HUpAlpha;
    private const long LAlphanum = LDigit | LAlpha;
    private const long HAlphanum = HAlpha;
    private const long LHex = LDigit;
    private const long HHex = 0x7E0000007EL;
    private const long LMark = 0x678200000000L;
    private const long HMark = 0x4000000080000000L;
    private const long LUnreserved = LAlphanum | LMark;
    private const long HUnreserved = HAlphanum | HMark;
    private const long LReserved = unchecked((long)0xAC00985000000000UL);
    private const long HReserved = 0x28000001L;
    private const long LEscaped = 1L;
    private const long LUric = LReserved | LUnreserved | LEscaped;
    private const long HUric = HReserved | HUnreserved;
    private const long LPchar = LUnreserved | LEscaped | 0x2400185000000000L;
    private const long HPchar = HUnreserved | 0x1L;
    private const long LPath = LPchar | 0x800800000000000L;
    private const long HPath = HPchar;
    private const long LDash = 0x200000000000L;
    private const long LDot = 0x400000000000L;
    private const long LUserInfo = LUnreserved | LEscaped | 0x2C00185000000000L;
    private const long HUserInfo = HUnreserved;
    private const long LRegName = LUnreserved | LEscaped | 0x2C00185000000000L;
    private const long HRegName = HUnreserved | 0x1L;
    private const long LServer = LUserInfo | LAlphanum | LDash | 0x400400000000000L;
    private const long HServer = HUserInfo | HAlphanum | 0x28000001L;
    private const long LServerPercent = LServer | 0x2000000000L;
    private const long HServerPercent = HServer;
    private const long LScheme = LAlpha | LDigit | 0x680000000000L;
    private const long HScheme = HAlpha;
    private const long LScopeId = LAlphanum | 0x400000000000L;
    private const long HScopeId = HAlphanum | 0x80000000L;

    private readonly string input;
    private int ipv6ByteCount;

    private JavaUri(string input)
    {
        this.input = input;
    }

    /// <summary>The scheme, as written; none for a relative reference.</summary>
    public string? Scheme { get; private set; }

    /// <summary>The host of a server-based authority, an IPv6 address in its brackets; none otherwise.</summary>
    public string? Host { get; private set; }

    /// <summary>The path as written (<c>getRawPath</c>); none for an opaque URI.</summary>
    public string? RawPath { get; private set; }

    /// <summary>The query as written (<c>getRawQuery</c>); none without <c>?</c>.</summary>
    public string? RawQuery { get; private set; }

    /// <summary>The URI that text is, none where Java throws <c>URISyntaxException</c>.</summary>
    public static JavaUri? Parse(string text)
    {
        var uri = new JavaUri(text);
        try
        {
            uri.Parse();
            return uri;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static FormatException Fail(string reason) => new(reason);

    private static bool Match(char character, long lowMask, long highMask) => character != 0 && (character < 64
        ? ((1L << character) & lowMask) != 0
        : character < 128 && ((1L << (character - 64)) & highMask) != 0);

    private static bool Visible(char character) =>
        character > 128 && !char.IsControl(character) && char.GetUnicodeCategory(character) is not
            (UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);

    private void Parse()
    {
        var n = input.Length;
        var p = Scan(0, n, "/?#", ":");
        if (p >= 0 && At(p, n, ':'))
        {
            if (p == 0)
            {
                throw Fail("Expected scheme name");
            }

            CheckChars(0, 1, LAlpha, HAlpha);
            CheckChars(1, p, LScheme, HScheme);
            Scheme = input[..p];
            p++;
            if (At(p, n, '/'))
            {
                p = ParseHierarchical(p, n);
            }
            else
            {
                var q = Scan(p, n, "#");
                if (q <= p)
                {
                    throw Fail("Expected scheme-specific part");
                }

                CheckChars(p, q, LUric, HUric);
                p = q;
            }
        }
        else
        {
            p = ParseHierarchical(0, n);
        }

        if (At(p, n, '#'))
        {
            CheckChars(p + 1, n, LUric, HUric);
            p = n;
        }

        if (p < n)
        {
            throw Fail("end of URI");
        }
    }

    private int ParseHierarchical(int start, int n)
    {
        var p = start;
        if (At(p, n, '/') && At(p + 1, n, '/'))
        {
            p += 2;
            var authorityEnd = Scan(p, n, "/?#");
            if (authorityEnd > p)
            {
                p = ParseAuthority(p, authorityEnd);
            }
            else if (authorityEnd >= n)
            {
                throw Fail("Expected authority");
            }
        }

        var q = Scan(p, n, "?#");
        CheckChars(p, q, LPath, HPath);
        RawPath = input[p..q];
        p = q;
        if (At(p, n, '?'))
        {
            p++;
            q = Scan(p, n, "#");
            CheckChars(p, q, LUric, HUric);
            RawQuery = input[p..q];
            p = q;
        }

        return p;
    }

    private int ParseAuthority(int start, int n)
    {
        var p = start;
        var q = p;
        FormatException? failure = null;
        var serverChars = Scan(p, n, "]") > p
            ? Scan(p, n, LServerPercent, HServerPercent) == n
            : Scan(p, n, LServer, HServer) == n;
        var regChars = Scan(p, n, LRegName, HRegName) == n;
        if (regChars && !serverChars)
        {
            return n;
        }

        var skipParseException = regChars;
        if (serverChars)
        {
            try
            {
                q = ParseServer(p, n, skipParseException);
                if (q < n)
                {
                    Host = null;
                    q = p;
                }
            }
            catch (FormatException server)
            {
                Host = null;
                failure = server;
                q = p;
            }
        }

        if (q < n && !regChars)
        {
            throw failure ?? Fail("Illegal character in authority");
        }

        return n;
    }

    private int ParseServer(int start, int n, bool skipParseException)
    {
        var p = start;
        var q = Scan(p, n, "/?#", "@");
        if (q >= p && At(q, n, '@'))
        {
            CheckChars(p, q, LUserInfo, HUserInfo);
            p = q + 1;
        }

        if (At(p, n, '['))
        {
            p++;
            q = Scan(p, n, "/?#", "]");
            if (q <= p || !At(q, n, ']'))
            {
                throw Fail("Expected closing bracket for IPv6 address");
            }

            var r = Scan(p, q, "%");
            if (r > p)
            {
                ParseIPv6Reference(p, r);
                if (r + 1 == q)
                {
                    throw Fail("scope id expected");
                }

                CheckChars(r + 1, q, LScopeId, HScopeId);
            }
            else
            {
                ParseIPv6Reference(p, q);
            }

            Host = input[(p - 1)..(q + 1)];
            p = q + 1;
        }
        else
        {
            q = ParseIPv4Address(p, n);
            if (q <= p)
            {
                q = ParseHostname(p, n, skipParseException);
            }

            p = q;
        }

        if (At(p, n, ':'))
        {
            p++;
            q = Scan(p, n, "/");
            if (q > p)
            {
                CheckChars(p, q, LDigit, 0L);
                if (!int.TryParse(input.AsSpan(p, q - p), NumberStyles.None, CultureInfo.InvariantCulture, out _))
                {
                    throw Fail("Malformed port number");
                }

                p = q;
            }
        }
        else if (p < n && skipParseException)
        {
            return p;
        }

        return p < n ? throw Fail("Expected port number") : p;
    }

    private int ScanByte(int start, int n)
    {
        var p = start;
        var q = Scan(p, n, LDigit, 0L);
        if (q <= p)
        {
            return q;
        }

        var i = p;
        int j;
        while ((j = Scan(i, q, '0')) > i)
        {
            i = j;
        }

        var significant = q - i;
        if (significant < 3)
        {
            return q;
        }

        return significant > 3 || int.Parse(input.AsSpan(p, q - p), CultureInfo.InvariantCulture) > 255 ? p : q;
    }

    private int ScanIPv4Address(int start, int n, bool strict)
    {
        var p = start;
        var m = Scan(p, n, LDigit | LDot, 0L);
        if (m <= p || (strict && m != n))
        {
            return -1;
        }

        for (var part = 0; part < 4; part++)
        {
            if (part > 0)
            {
                var dot = Scan(p, m, '.');
                if (dot <= p)
                {
                    return strict ? throw Fail("Malformed IPv4 address") : -1;
                }

                p = dot;
            }

            var q = ScanByte(p, m);
            if (q <= p)
            {
                return strict ? throw Fail("Malformed IPv4 address") : -1;
            }

            p = q;
        }

        return p < m ? (strict ? throw Fail("Malformed IPv4 address") : -1) : p;
    }

    private int TakeIPv4Address(int start, int n)
    {
        var p = ScanIPv4Address(start, n, true);
        return p <= start ? throw Fail("Expected IPv4 address") : p;
    }

    private int ParseIPv4Address(int start, int n)
    {
        var p = ScanIPv4Address(start, n, false);
        if (p == -1)
        {
            return p;
        }

        if (p > start && p < n && input[p] != ':')
        {
            return -1;
        }

        if (p > start)
        {
            Host = input[start..p];
        }

        return p;
    }

    private int ParseHostname(int start, int n, bool skipParseException)
    {
        var p = start;
        var l = -1;
        do
        {
            var q = Scan(p, n, LAlphanum, HAlphanum);
            if (q <= p)
            {
                break;
            }

            l = p;
            p = q;
            q = Scan(p, n, LAlphanum | LDash, HAlphanum);
            if (q > p)
            {
                if (input[q - 1] == '-')
                {
                    throw Fail("Illegal character in hostname");
                }

                p = q;
            }

            q = Scan(p, n, '.');
            if (q <= p)
            {
                break;
            }

            p = q;
        }
        while (p < n);

        if (p < n && !At(p, n, ':'))
        {
            return skipParseException ? p : throw Fail("Illegal character in hostname");
        }

        if (l < 0)
        {
            throw Fail("Expected hostname");
        }

        if (l > start && !Match(input[l], LAlpha, HAlpha))
        {
            throw Fail("Illegal character in hostname");
        }

        Host = input[start..p];
        return p;
    }

    private void ParseIPv6Reference(int start, int n)
    {
        var p = start;
        var compressedZeros = false;
        var q = ScanHexSeq(p, n);
        if (q > p)
        {
            p = q;
            if (At(p, n, "::"))
            {
                compressedZeros = true;
                p = ScanHexPost(p + 2, n);
            }
            else if (At(p, n, ':'))
            {
                p = TakeIPv4Address(p + 1, n);
                ipv6ByteCount += 4;
            }
        }
        else if (At(p, n, "::"))
        {
            compressedZeros = true;
            p = ScanHexPost(p + 2, n);
        }

        if (p < n || ipv6ByteCount > 16 || (!compressedZeros && ipv6ByteCount < 16) || (compressedZeros && ipv6ByteCount == 16))
        {
            throw Fail("Malformed IPv6 address");
        }
    }

    private int ScanHexPost(int start, int n)
    {
        var p = start;
        if (p == n)
        {
            return p;
        }

        var q = ScanHexSeq(p, n);
        if (q > p)
        {
            p = q;
            if (At(p, n, ':'))
            {
                p = TakeIPv4Address(p + 1, n);
                ipv6ByteCount += 4;
            }
        }
        else
        {
            p = TakeIPv4Address(p, n);
            ipv6ByteCount += 4;
        }

        return p;
    }

    private int ScanHexSeq(int start, int n)
    {
        var p = start;
        var q = Scan(p, n, LHex, HHex);
        if (q <= p || At(q, n, '.'))
        {
            return -1;
        }

        if (q > p + 4)
        {
            throw Fail("IPv6 hexadecimal digit sequence too long");
        }

        ipv6ByteCount += 2;
        p = q;
        while (p < n && At(p, n, ':') && !At(p + 1, n, ':'))
        {
            p++;
            q = Scan(p, n, LHex, HHex);
            if (q <= p)
            {
                throw Fail("Expected digits for an IPv6 address");
            }

            if (At(q, n, '.'))
            {
                p--;
                break;
            }

            if (q > p + 4)
            {
                throw Fail("IPv6 hexadecimal digit sequence too long");
            }

            ipv6ByteCount += 2;
            p = q;
        }

        return p;
    }

    private bool At(int start, int end, char character) => start < end && input[start] == character;

    private bool At(int start, int end, string text) =>
        text.Length <= end - start && string.CompareOrdinal(input, start, text, 0, text.Length) == 0;

    private int Scan(int start, int end, char character) => start < end && input[start] == character ? start + 1 : start;

    private int Scan(int start, int end, string error, string stop)
    {
        var p = start;
        while (p < end)
        {
            var character = input[p];
            if (error.Contains(character, StringComparison.Ordinal))
            {
                return -1;
            }

            if (stop.Contains(character, StringComparison.Ordinal))
            {
                break;
            }

            p++;
        }

        return p;
    }

    private int Scan(int start, int end, string stop) => Scan(start, end, "", stop);

    private int Scan(int start, int n, long lowMask, long highMask)
    {
        var p = start;
        while (p < n)
        {
            var character = input[p];
            if (Match(character, lowMask, highMask))
            {
                p++;
                continue;
            }

            if ((lowMask & LEscaped) == 0)
            {
                break;
            }

            var q = ScanEscape(p, n, character);
            if (q <= p)
            {
                break;
            }

            p = q;
        }

        return p;
    }

    private int ScanEscape(int start, int n, char first)
    {
        if (first == '%')
        {
            return start + 3 <= n && Match(input[start + 1], LHex, HHex) && Match(input[start + 2], LHex, HHex)
                ? start + 3
                : throw Fail("Malformed escape pair");
        }

        return Visible(first) ? start + 1 : start;
    }

    private void CheckChars(int start, int end, long lowMask, long highMask)
    {
        if (Scan(start, end, lowMask, highMask) < end)
        {
            throw Fail("Illegal character");
        }
    }
}
