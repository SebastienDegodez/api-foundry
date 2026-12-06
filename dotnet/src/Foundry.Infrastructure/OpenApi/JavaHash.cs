using Foundry.Domain.SharedKernel;
using System.Numerics;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// <c>hashCode</c> of the Java objects swagger-parser holds as examples (a <c>HashSet</c> of them is iterated by bucket, so
/// the order of an aggregated <c>example</c> list depends on it): <c>String</c>, <c>Integer</c>, <c>Long</c>, <c>Boolean</c>,
/// <c>BigDecimal</c> and Jackson's tree nodes.
/// </summary>
internal static class JavaHash
{
    public static int Of(string text)
    {
        var hash = 0;
        foreach (var character in text)
        {
            hash = unchecked((31 * hash) + character);
        }

        return hash;
    }

    public static int Of(long value) => unchecked((int)(value ^ (long)((ulong)value >> 32)));

    public static int Of(bool value) => value ? 1231 : 1237;

    public static int Of(double value) => Of(BitConverter.DoubleToInt64Bits(value));

    /// <summary><c>BigDecimal.hashCode</c>: <c>31 * unscaledValue.hashCode() + scale</c>.</summary>
    public static int Of(BigDecimal value)
    {
        var plain = value.ToPlainString();
        var negative = plain.StartsWith('-');
        var digits = plain.Replace("-", string.Empty, StringComparison.Ordinal).Replace(".", string.Empty, StringComparison.Ordinal);
        if (value.Scale < 0)
        {
            digits = digits[..Math.Max(1, digits.Length + value.Scale)];
        }

        var magnitude = BigInteger.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
        return unchecked((31 * Of(negative ? -magnitude : magnitude)) + value.Scale);
    }

    /// <summary><c>BigInteger.hashCode</c>: the 32-bit words of the magnitude, most significant first, times the sign.</summary>
    public static int Of(BigInteger value)
    {
        var bytes = BigInteger.Abs(value).ToByteArray(isUnsigned: true, isBigEndian: true);
        var padded = new byte[(bytes.Length + 3) / 4 * 4];
        bytes.CopyTo(padded, padded.Length - bytes.Length);
        var hash = 0;
        for (var at = 0; at < padded.Length; at += 4)
        {
            hash = unchecked((31 * hash) + (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(padded.AsSpan(at, 4)));
        }

        return unchecked(hash * value.Sign);
    }

    /// <summary>
    /// The hash of an integer example as swagger-parser holds it: an <c>Integer</c> when it fits an <c>int</c>, else a
    /// <c>BigDecimal</c> of scale 0 (proved against the Java reader on integers beyond the <c>int</c> range).
    /// </summary>
    public static int OfInteger(BigInteger value) =>
        value >= int.MinValue && value <= int.MaxValue ? (int)value : unchecked(31 * Of(value));

    /// <summary>The hash of a Jackson tree node (<c>ObjectNode</c>, <c>ArrayNode</c>, <c>TextNode</c>, <c>IntNode</c>…).</summary>
    public static int OfNode(Doc node) => node.Kind switch
    {
        DocKind.Text => Of(node.TextValue!),
        DocKind.Integer => OfInteger(node.IntegerValue),
        DocKind.Float => Of(node.RealValue),
        DocKind.Boolean => node.BooleanValue ? 3 : 1,
        DocKind.Null => 4,
        DocKind.Object => node.Fields.Aggregate(0, (sum, field) => unchecked(sum + (Of(field.Key) ^ OfNode(field.Value)))),
        _ => node.Items.Aggregate(1, (hash, item) => unchecked((31 * hash) + OfNode(item))),
    };
}
