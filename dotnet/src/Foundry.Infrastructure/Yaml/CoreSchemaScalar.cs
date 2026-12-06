using System.Globalization;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.Yaml;

/// <summary>The type YAML 1.2's core schema gives a scalar.</summary>
internal enum CoreSchemaType
{
    Null,
    Boolean,
    Integer,
    Float,
    String,
}

/// <summary>
/// YAML 1.2's core schema, written once for every YAML reader of Foundry
/// (<see href="https://yaml.org/spec/1.2.2/#1023-core-schema"/>). A tag decides first: <c>!!null</c>, <c>!!bool</c>,
/// <c>!!int</c>, <c>!!float</c> give their type, <c>!!str</c>, the non-specific <c>!</c> and any tag outside the core
/// schema a string. An untagged quoted scalar is a string. An untagged plain scalar is resolved by its spelling: null
/// (<c>~</c>, <c>null</c>, <c>Null</c>, <c>NULL</c>, nothing), boolean (<c>true</c>, <c>True</c>, <c>TRUE</c> and their
/// <c>false</c> forms), integer (decimal, <c>0o</c> octal, <c>0x</c> hexadecimal), float (decimal or exponent,
/// <c>.inf</c>, <c>-.inf</c>, <c>+.inf</c>, <c>.nan</c> in three casings); anything else is a string.
/// </summary>
internal static partial class CoreSchemaScalar
{
    private const string CoreTag = "tag:yaml.org,2002:";

    /// <summary>The core schema type of a scalar, from its tag, its style and its value.</summary>
    internal static CoreSchemaType TypeOf(YamlScalarNode scalar)
    {
        if (!scalar.Tag.IsEmpty)
        {
            return scalar.Tag.Value switch
            {
                CoreTag + "null" => CoreSchemaType.Null,
                CoreTag + "bool" => CoreSchemaType.Boolean,
                CoreTag + "int" => CoreSchemaType.Integer,
                CoreTag + "float" => CoreSchemaType.Float,
                _ => CoreSchemaType.String,
            };
        }

        var value = scalar.Value ?? string.Empty;
        return scalar.Style != ScalarStyle.Plain ? CoreSchemaType.String
            : value is "" or "~" or "null" or "Null" or "NULL" ? CoreSchemaType.Null
            : Boolean(value) is not null ? CoreSchemaType.Boolean
            : IntegerSpelling().IsMatch(value) ? CoreSchemaType.Integer
            : Float(value) is not null ? CoreSchemaType.Float
            : CoreSchemaType.String;
    }

    /// <summary>The value of a core schema boolean; <see langword="null"/> for any other spelling.</summary>
    internal static bool? Boolean(string value) => value switch
    {
        "true" or "True" or "TRUE" => true,
        "false" or "False" or "FALSE" => false,
        _ => null,
    };

    /// <summary>The value of a core schema integer within a long; <see langword="null"/> for any other spelling or a larger one.</summary>
    internal static long? Integer(string value)
    {
        if (!IntegerSpelling().IsMatch(value))
        {
            return null;
        }

        return value switch
        {
            ['0', 'x', .. var hex] => long.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number) && number >= 0 ? number : null,
            ['0', 'o', .. var octal] => Octal(octal),
            _ => long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : null,
        };
    }

    /// <summary>
    /// The value of a core schema float: <see cref="double.PositiveInfinity"/>, <see cref="double.NegativeInfinity"/> or
    /// <see cref="double.NaN"/> for <c>.inf</c>, <c>-.inf</c>, <c>.nan</c>; <see langword="null"/> for any other spelling
    /// (<c>Infinity</c>, <c>NaN</c>, <c>1_000</c>).
    /// </summary>
    internal static double? Float(string value) => value switch
    {
        ".inf" or ".Inf" or ".INF" or "+.inf" or "+.Inf" or "+.INF" => double.PositiveInfinity,
        "-.inf" or "-.Inf" or "-.INF" => double.NegativeInfinity,
        ".nan" or ".NaN" or ".NAN" => double.NaN,
        _ when FloatSpelling().IsMatch(value) => double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture),
        _ => null,
    };

    private static long? Octal(string digits)
    {
        long number = 0;
        foreach (var digit in digits)
        {
            if (number > long.MaxValue >> 3)
            {
                return null;
            }

            number = (number << 3) | (long)(digit - '0');
        }

        return number;
    }

    [GeneratedRegex(@"\A(?:[-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex IntegerSpelling();

    [GeneratedRegex(@"\A[-+]?(?:\.[0-9]+|[0-9]+(?:\.[0-9]*)?)(?:[eE][-+]?[0-9]+)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex FloatSpelling();
}
