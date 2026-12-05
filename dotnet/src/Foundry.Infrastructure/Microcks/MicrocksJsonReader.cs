using System.Globalization;
using System.Numerics;
using System.Text;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads the first JSON value of a text as Jackson 2.21 does with its defaults (strict JSON, no comment, no trailing comma,
/// no leading zero, no <c>NaN</c>; at most 1000 levels, 1000 characters in a number, 20 million in a string, 50000 in a name):
/// what follows that first value is not read. Anything else is a <see cref="FormatException"/>.
/// </summary>
internal sealed class MicrocksJsonReader(string json)
{
    private const int MaxDepth = 1000;
    private const int MaxNumber = 1000;
    private const int MaxText = 20_000_000;
    private const int MaxName = 50_000;

    private int position;

    public MicrocksJson First()
    {
        SkipSpace();
        if (position >= json.Length)
        {
            return MicrocksJson.Missing;
        }
        var start = position;
        var value = Value(1);
        var number = json[start] is '-' or (>= '0' and <= '9');
        if (number && position < json.Length && !IsSpace(json[position]))
        {
            throw Broken("Expected space separating root-level values");
        }
        return value;
    }

    private MicrocksJson Value(int depth) => position >= json.Length ? throw Broken("Unexpected end-of-input") : json[position] switch
    {
        '{' => Members(depth),
        '[' => Elements(depth),
        '"' => MicrocksJson.Of(Text(MaxText)),
        't' => Literal("true", MicrocksJson.True),
        'f' => Literal("false", MicrocksJson.False),
        'n' => Literal("null", MicrocksJson.Null),
        '-' or (>= '0' and <= '9') => Number(),
        _ => throw Broken("Unexpected character"),
    };

    private MicrocksJson Members(int depth)
    {
        Deeper(depth);
        position++;
        var members = new Dictionary<string, MicrocksJson>();
        SkipSpace();
        if (Take('}'))
        {
            return MicrocksJson.Of(members);
        }
        do
        {
            SkipSpace();
            var name = position < json.Length && json[position] == '"' ? Text(MaxName) : throw Broken("Expected a name");
            SkipSpace();
            Expect(':');
            SkipSpace();
            members[name] = Value(depth + 1);
            SkipSpace();
        }
        while (Take(','));
        Expect('}');
        return MicrocksJson.Of(members);
    }

    private MicrocksJson Elements(int depth)
    {
        Deeper(depth);
        position++;
        var items = new List<MicrocksJson>();
        SkipSpace();
        if (Take(']'))
        {
            return MicrocksJson.Of(items);
        }
        do
        {
            SkipSpace();
            items.Add(Value(depth + 1));
            SkipSpace();
        }
        while (Take(','));
        Expect(']');
        return MicrocksJson.Of(items);
    }

    private MicrocksJson Literal(string word, MicrocksJson value)
    {
        if (string.CompareOrdinal(json, position, word, 0, word.Length) != 0)
        {
            throw Broken("Unrecognized token");
        }
        position += word.Length;
        if (position < json.Length && (char.IsLetterOrDigit(json[position]) || json[position] is '_' or '$'))
        {
            throw Broken("Unrecognized token");
        }
        return value;
    }

    private MicrocksJson Number()
    {
        var start = position;
        var real = false;
        Take('-');
        Digits(leadingZeroAlone: true);
        if (Take('.'))
        {
            real = true;
            Digits(leadingZeroAlone: false);
        }
        if (position < json.Length && json[position] is 'e' or 'E')
        {
            real = true;
            position++;
            _ = Take('+') || Take('-');
            Digits(leadingZeroAlone: false);
        }
        var written = json[start..position];
        return written.Length > MaxNumber
            ? throw Broken("Number length exceeds the maximum")
            : real ? MicrocksJson.Of(double.Parse(written, NumberStyles.Float, CultureInfo.InvariantCulture))
            : MicrocksJson.Of(BigInteger.Parse(written, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
    }

    private void Digits(bool leadingZeroAlone)
    {
        var start = position;
        while (position < json.Length && char.IsAsciiDigit(json[position]))
        {
            position++;
        }
        if (position == start || (leadingZeroAlone && json[start] == '0' && position - start > 1))
        {
            throw Broken("Invalid number");
        }
    }

    /// <summary>The characters of a string up to its closing quote (the opening one at the position), a lone surrogate escape kept as it is.</summary>
    private string Text(int limit)
    {
        position++;
        var text = new StringBuilder();
        while (true)
        {
            if (position >= json.Length)
            {
                throw Broken("Unexpected end-of-input in a string");
            }
            var character = json[position++];
            if (character == '"')
            {
                return text.ToString();
            }
            text.Append(character == '\\' ? Escape() : character < ' ' ? throw Broken("Illegal unquoted character") : character);
            if (text.Length > limit)
            {
                throw Broken("String length exceeds the maximum");
            }
        }
    }

    private char Escape()
    {
        if (position >= json.Length)
        {
            throw Broken("Unexpected end-of-input in a string");
        }
        var escaped = json[position++];
        return escaped switch
        {
            '"' or '\\' or '/' => escaped,
            'b' => '\b',
            'f' => '\f',
            'n' => '\n',
            'r' => '\r',
            't' => '\t',
            'u' => Unicode(),
            _ => throw Broken("Unrecognized character escape"),
        };
    }

    private char Unicode()
    {
        if (position + 4 > json.Length || !ushort.TryParse(json.AsSpan(position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
        {
            throw Broken("Unexpected character in a unicode escape");
        }
        position += 4;
        return (char)code;
    }

    private void Deeper(int depth)
    {
        if (depth > MaxDepth)
        {
            throw Broken("Document nesting depth exceeds the maximum of " + MaxDepth.ToString(CultureInfo.InvariantCulture));
        }
    }

    private void SkipSpace()
    {
        while (position < json.Length && IsSpace(json[position]))
        {
            position++;
        }
    }

    private static bool IsSpace(char character) => character is ' ' or '\t' or '\n' or '\r';

    private bool Take(char expected)
    {
        var found = position < json.Length && json[position] == expected;
        position += found ? 1 : 0;
        return found;
    }

    private void Expect(char expected)
    {
        if (!Take(expected))
        {
            throw Broken("Expected " + expected);
        }
    }

    private FormatException Broken(string reason) => new(reason + " at " + position.ToString(CultureInfo.InvariantCulture));
}
