using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Foundry.Infrastructure.Shared;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.Shared.Yaml;

/// <summary>
/// The node a YAML scalar becomes in Jackson's YAML parser (jackson-dataformat-yaml 2.x <c>YAMLParser._decodeScalar</c>):
/// an implicit scalar typed by SnakeYAML's YAML 1.1 <c>Resolver</c> (a plain <c>false</c>, <c>no</c> or <c>off</c> is a
/// boolean, <c>010</c> the integer 8, <c>0x1E</c> 30, <c>1_0</c> 10, <c>3.0</c> a float, <c>~</c> or nothing null, a
/// quoted scalar text), an explicit tag (<c>!!int</c>, <c>!!bool</c>, <c>!!float</c>, <c>!!null</c>, <c>!!binary</c>)
/// read as Jackson reads it, any other tag text. A number Jackson cannot decode (<c>!!int 08</c>, <c>.inf</c>, more than
/// 1 000 characters: <c>StreamReadConstraints</c>) or a binary that is not base64 is refused with
/// <see cref="IOException"/>, as Jackson refuses the whole document.
/// </summary>
internal static partial class JacksonYamlScalars
{
    private const string CoreSchema = "tag:yaml.org,2002:";
    private const int MaxNumberLength = 1000;

    public static JacksonNode Decode(Scalar scalar)
    {
        var value = scalar.Value;
        var tag = scalar.Tag.IsEmpty ? null : scalar.Tag.Value;
        if (tag is null || tag == "!")
        {
            var implicitPlain = (scalar.Style == YamlDotNet.Core.ScalarStyle.Plain && tag is null) || tag == "!";
            return Implicit(value, implicitPlain);
        }

        return Tagged(value, tag);
    }

    private static JacksonNode Implicit(string value, bool implicitPlain) => Resolve(value, implicitPlain) switch
    {
        Resolved.Int => Number(value),
        Resolved.Float => Float(value),
        Resolved.Bool => Boolean(value) is { } truth ? JacksonNode.Boolean(truth) : JacksonNode.Text(value),
        Resolved.Null => JacksonNode.Null(),
        _ => JacksonNode.Text(value),
    };

    private static JacksonNode Tagged(string value, string tag)
    {
        if (tag == CoreSchema)
        {
            // SnakeYAML refuses a tag handle without suffix (`!! 3`: "expected URI"), YamlDotNet reads it.
            throw Refused("tag");
        }

        var typeTag = tag.StartsWith(CoreSchema, StringComparison.Ordinal) ? tag[CoreSchema.Length..] : tag;
        if (tag.StartsWith(CoreSchema, StringComparison.Ordinal) && typeTag.Contains(',', StringComparison.Ordinal))
        {
            typeTag = typeTag.Split(',')[0];
        }

        if (typeTag == "binary")
        {
            return MimeBase64Valid(value.Trim()) ? JacksonNode.Binary() : throw Refused("binary");
        }

        if (typeTag == "bool")
        {
            return Boolean(value) is { } truth ? JacksonNode.Boolean(truth) : JacksonNode.Text(value);
        }

        return value.Length == 0 ? JacksonNode.Text(value) : typeTag switch
        {
            "int" => Number(value),
            "float" => Float(value),
            "null" => JacksonNode.Null(),
            _ => JacksonNode.Text(value),
        };
    }

    private enum Resolved
    {
        Str,
        Bool,
        Int,
        Float,
        Merge,
        Null,
        Timestamp,
        Yaml,
    }

    /// <summary>SnakeYAML's <c>Resolver.resolve</c>: the resolvers of the first character in their order, then those of none.</summary>
    private static Resolved Resolve(string value, bool implicitPlain)
    {
        if (!implicitPlain)
        {
            return Resolved.Str;
        }

        var first = value.Length == 0 ? (char?)null : value[0];
        foreach (var (tag, pattern, limit, firsts) in Resolvers)
        {
            if (firsts is not null && first is { } character && firsts.Contains(character, StringComparison.Ordinal)
                && value.Length <= limit && pattern.IsMatch(value))
            {
                return tag;
            }
        }

        foreach (var (tag, pattern, limit, firsts) in Resolvers)
        {
            if (firsts is null && value.Length <= limit && pattern.IsMatch(value))
            {
                return tag;
            }
        }

        return Resolved.Str;
    }

    private static readonly (Resolved Tag, Regex Pattern, int Limit, string? Firsts)[] Resolvers =
    [
        (Resolved.Bool, BoolPattern(), 10, "yYnNtTfFoO"),
        (Resolved.Int, IntPattern(), 1024, "-+0123456789"),
        (Resolved.Float, FloatPattern(), 1024, "-+0123456789."),
        (Resolved.Merge, MergePattern(), 10, "<"),
        (Resolved.Null, NullPattern(), 10, "~nN"),
        (Resolved.Null, NullPattern(), 10, null),
        (Resolved.Null, EmptyPattern(), 10, null),
        (Resolved.Timestamp, TimestampPattern(), 50, "0123456789"),
        (Resolved.Yaml, YamlPattern(), 10, "!&*"),
    ];

    /// <summary><c>_matchYAMLBoolean</c>: <c>y</c>, <c>n</c>, <c>no</c>, <c>on</c>, <c>yes</c>, <c>off</c>, <c>true</c>, <c>false</c> in any case.</summary>
    private static bool? Boolean(string value) => value.Length switch
    {
        1 when value[0] is 'y' or 'Y' => true,
        1 when value[0] is 'n' or 'N' => false,
        2 when value.Equals("no", StringComparison.OrdinalIgnoreCase) => false,
        2 when value.Equals("on", StringComparison.OrdinalIgnoreCase) => true,
        3 when value.Equals("yes", StringComparison.OrdinalIgnoreCase) => true,
        3 when value.Equals("off", StringComparison.OrdinalIgnoreCase) => false,
        4 when value.Equals("true", StringComparison.OrdinalIgnoreCase) => true,
        5 when value.Equals("false", StringComparison.OrdinalIgnoreCase) => false,
        _ => null,
    };

    /// <summary><c>_cleanYamlFloat</c> then <c>getDoubleValue</c>: refused past 1 000 characters or when <c>Double.parseDouble</c> refuses.</summary>
    private static JacksonNode Float(string value)
    {
        var cleaned = value.Contains('_', StringComparison.Ordinal) && value.Length > 0
            ? (value[0] == '+' ? value[1..] : value).Replace("_", string.Empty, StringComparison.Ordinal)
            : value;
        return cleaned.Length > MaxNumberLength || JavaNumbers.ParseDouble(cleaned) is not { } number
            ? throw Refused("float")
            : JacksonNode.Float(JavaNumbers.Text(number));
    }

    /// <summary><c>_decodeNumberScalar</c>, then the value Jackson builds of it.</summary>
    private static JacksonNode Number(string value)
    {
        var negative = value[0] == '-';
        var i = value[0] is '-' or '+' ? 1 : 0;
        if (value.Length == i)
        {
            throw Refused("int");
        }

        return value[i] == '0' ? Prefixed(value, i + 1, negative) : Decimal(value, i, negative);
    }

    private static JacksonNode Prefixed(string value, int i, bool negative)
    {
        if (i == value.Length)
        {
            return JacksonNode.Integer(BigInteger.Zero);
        }

        return value[i] switch
        {
            'b' or 'B' => Radix(value, i + 1, negative, 2, 31, 63),
            'x' or 'X' => Radix(value, i + 1, negative, 16, 7, 15),
            (>= '0' and <= '9') or '_' => Radix(value, i, negative, 8, 10, 21),
            _ => JacksonNode.Text(value),
        };
    }

    /// <summary>A binary, hexadecimal or octal integer: an int, a long or a big integer by its digit count, as Jackson decodes it.</summary>
    private static JacksonNode Radix(string value, int i, bool negative, int radix, int intDigits, int longDigits)
    {
        var cleansed = value[i..].Replace("_", string.Empty, StringComparison.Ordinal);
        if (cleansed.Length <= intDigits)
        {
            var parsed = (int)(JavaInteger(cleansed, radix, int.MinValue, int.MaxValue) ?? throw Refused("int"));
            return JacksonNode.Integer(negative ? unchecked(-parsed) : parsed);
        }

        if (cleansed.Length <= longDigits)
        {
            var parsed = (long)(JavaInteger(cleansed, radix, long.MinValue, long.MaxValue) ?? throw Refused("int"));
            return JacksonNode.Integer(negative ? unchecked(-parsed) : parsed);
        }

        if (cleansed.Length > MaxNumberLength)
        {
            throw Refused("int");
        }

        var big = JavaInteger(cleansed, radix, null, null) ?? throw Refused("int");
        return JacksonNode.Integer(negative ? -big : big);
    }

    private static JacksonNode Decimal(string value, int i, bool negative)
    {
        var underscores = false;
        for (; i < value.Length; i++)
        {
            var character = value[i];
            if (character is >= '0' and <= '9')
            {
                continue;
            }

            if (character != '_')
            {
                return JacksonNode.Text(value);
            }

            underscores = true;
        }

        var cleaned = underscores ? CleanInteger(value) : value;
        var length = cleaned.Length - (negative ? 1 : 0);
        if (length > 18 && cleaned.Length > MaxNumberLength)
        {
            throw Refused("int");
        }

        return JacksonNode.Integer(JavaInteger(cleaned, 10, null, null) ?? throw Refused("int"));
    }

    /// <summary><c>_cleanYamlInt</c>: the leading plus and the underscores removed; nothing left, or a lone minus, refused.</summary>
    private static string CleanInteger(string value)
    {
        var cleaned = (value[0] == '+' ? value[1..] : value).Replace("_", string.Empty, StringComparison.Ordinal);
        return cleaned.Length == 0 || cleaned == "-" ? throw Refused("int") : cleaned;
    }

    /// <summary>
    /// <c>Integer.parseInt</c>, <c>Long.parseLong</c> or <c>new BigInteger</c> in that radix: an optional sign then at least
    /// one digit (<c>Character.digit</c>: any Unicode decimal digit, ASCII and full-width Latin letters), within the bounds;
    /// none otherwise.
    /// </summary>
    private static BigInteger? JavaInteger(string text, int radix, BigInteger? min, BigInteger? max)
    {
        var start = text.Length > 0 && text[0] is '-' or '+' ? 1 : 0;
        if (text.Length == start)
        {
            return null;
        }

        var value = BigInteger.Zero;
        foreach (var character in text.AsSpan(start))
        {
            var digit = Digit(character, radix);
            if (digit < 0)
            {
                return null;
            }

            value = (value * radix) + digit;
        }

        value = text[0] == '-' ? -value : value;
        return (min is { } low && value < low) || (max is { } high && value > high) ? null : value;
    }

    private static int Digit(char character, int radix)
    {
        var value = CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.DecimalDigitNumber
            ? CharUnicodeInfo.GetDecimalDigitValue(character)
            : character switch
            {
                >= 'a' and <= 'z' => character - 'a' + 10,
                >= 'A' and <= 'Z' => character - 'A' + 10,
                >= 'Ａ' and <= 'Ｚ' => character - 'Ａ' + 10,
                >= 'ａ' and <= 'ｚ' => character - 'ａ' + 10,
                _ => -1,
            };
        return value < radix ? value : -1;
    }

    /// <summary>
    /// Whether Jackson's <c>Base64Variants.MIME</c> decodes that text (<c>Base64Variant.decode</c>): white space (up to
    /// <c>' '</c>) skipped only before a quadruplet, padding required.
    /// </summary>
    private static bool MimeBase64Valid(string text)
    {
        var position = 0;
        while (true)
        {
            while (position < text.Length && text[position] <= ' ')
            {
                position++;
            }

            if (position >= text.Length)
            {
                return true;
            }

            if (!Quadruplet(text, ref position))
            {
                return false;
            }
        }
    }

    private static bool Quadruplet(string text, ref int position)
    {
        if (Bits(text[position++]) < 0 || position >= text.Length || Bits(text[position++]) < 0 || position >= text.Length)
        {
            return false;
        }

        var third = Bits(text[position++]);
        if (third == -2)
        {
            return position < text.Length && text[position++] == '=';
        }

        if (third < 0 || position >= text.Length)
        {
            return false;
        }

        return Bits(text[position++]) is >= 0 or -2;
    }

    private static int Bits(char character) => character switch
    {
        >= 'A' and <= 'Z' => character - 'A',
        >= 'a' and <= 'z' => character - 'a' + 26,
        >= '0' and <= '9' => character - '0' + 52,
        '+' => 62,
        '/' => 63,
        '=' => -2,
        _ => -1,
    };

    private static IOException Refused(string kind) => new($"A YAML {kind} scalar Jackson does not decode");

    [GeneratedRegex(@"^(?:yes|Yes|YES|no|No|NO|true|True|TRUE|false|False|FALSE|on|On|ON|off|Off|OFF)\z", RegexOptions.CultureInvariant)]
    private static partial Regex BoolPattern();

    [GeneratedRegex(@"^(?:[-+]?0b_*[0-1][0-1_]*|[-+]?0_*[0-7][0-7_]*|[-+]?(?:0|[1-9][0-9_]*)|[-+]?0x_*[0-9a-fA-F][0-9a-fA-F_]*|[-+]?[1-9][0-9_]*(?::[0-5]?[0-9])+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex IntPattern();

    [GeneratedRegex(@"^([-+]?(?:[0-9][0-9_]*)\.[0-9_]*(?:[eE][-+]?[0-9]+)?|[-+]?(?:[0-9][0-9_]*)(?:[eE][-+]?[0-9]+)|[-+]?\.[0-9_]+(?:[eE][-+]?[0-9]+)?|[-+]?[0-9][0-9_]*(?::[0-5]?[0-9])+\.[0-9_]*|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN))\z", RegexOptions.CultureInvariant)]
    private static partial Regex FloatPattern();

    [GeneratedRegex(@"^(?:<<)\z", RegexOptions.CultureInvariant)]
    private static partial Regex MergePattern();

    [GeneratedRegex(@"^(?:~|null|Null|NULL| )\z", RegexOptions.CultureInvariant)]
    private static partial Regex NullPattern();

    [GeneratedRegex(@"^\z", RegexOptions.CultureInvariant)]
    private static partial Regex EmptyPattern();

    [GeneratedRegex(@"^(?:[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]|[0-9][0-9][0-9][0-9]-[0-9][0-9]?-[0-9][0-9]?(?:[Tt]|[ \t]+)[0-9][0-9]?:[0-9][0-9]:[0-9][0-9](?:\.[0-9]*)?(?:[ \t]*(?:Z|[-+][0-9][0-9]?(?::[0-9][0-9])?))?)\z", RegexOptions.CultureInvariant)]
    private static partial Regex TimestampPattern();

    [GeneratedRegex(@"^(?:!|&|\*)\z", RegexOptions.CultureInvariant)]
    private static partial Regex YamlPattern();
}
