using Foundry.Domain.SharedKernel;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// Whether a value the schema's type admits also keeps its constraints: a number within its range, a text in its known
/// format (<c>uuid</c>, <c>date</c>, <c>date-time</c>, <c>email</c>, <c>uri</c>, <c>ipv4</c>), matching its pattern and
/// within its length. An unknown format or an unreadable pattern judges nothing.
/// </summary>
internal static partial class SchemaAcceptance
{
    internal static bool ConstraintsAdmit(SchemaSpecification schema, ExampleValue value)
    {
        if (value.IsNumber())
        {
            return schema.Range.Admits(new BigDecimal(value.Json));
        }
        if (!value.IsText())
        {
            return true;
        }
        var text = value.Text();
        return FormatAdmits(schema.Format, text)
            && (schema.CompiledPattern()?.IsMatch(text) ?? true)
            && schema.Length.Admits(text.Length);
    }

    private static bool FormatAdmits(string? format, string text) => (format is null ? null : Format(format))?.IsMatch(text) ?? true;

    private static Regex? Format(string format) =>
        format switch
        {
            "uuid" => Uuid(),
            "date" => Date(),
            "date-time" => DateTime(),
            "email" => Email(),
            "uri" => Uri(),
            "ipv4" => Ipv4(),
            _ => null,
        };

    [GeneratedRegex("\\A[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\\z")]
    private static partial Regex Uuid();

    [GeneratedRegex("\\A[0-9]{4}-[0-9]{2}-[0-9]{2}\\z")]
    private static partial Regex Date();

    [GeneratedRegex("\\A[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}(:[0-9]{2}(\\.[0-9]+)?)?(Z|[+-][0-9]{2}:[0-9]{2})\\z")]
    private static partial Regex DateTime();

    [GeneratedRegex("\\A[^@ \\t\\n\\x0B\\f\\r]+@[^@ \\t\\n\\x0B\\f\\r]+\\.[^@ \\t\\n\\x0B\\f\\r]+\\z")]
    private static partial Regex Email();

    [GeneratedRegex("\\A[a-zA-Z][a-zA-Z0-9+.-]*:[^ \\t\\n\\x0B\\f\\r]+\\z")]
    private static partial Regex Uri();

    [GeneratedRegex("\\A((25[0-5]|2[0-4][0-9]|1?[0-9]?[0-9])\\.){3}(25[0-5]|2[0-4][0-9]|1?[0-9]?[0-9])\\z")]
    private static partial Regex Ipv4();
}
