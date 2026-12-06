using System.Collections;
using System.Reflection;
using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.UnitTest.OpenApi;

/// <summary>
/// The outline of what the reader reads of a contract, in the very format of <c>scripts/migration/ReaderOutline.java</c> (the
/// outline of the Java reader, frozen in <c>docs/migration/golden/openapi-reader/outlines.json</c>): the API, every operation in order
/// with its parameters, request body and responses, every schema as one nested line.
/// </summary>
internal static class OpenApiOutline
{
    public static string Of(string content, string name)
    {
        try
        {
            var contract = new SwaggerContractReader().Read(new ContractDocument(name, content));
            var outline = new StringBuilder();
            outline.Append("API ").Append(contract.Api.Name.Value).Append(' ').Append(contract.Api.Version.Value).Append('\n');
            foreach (var operation in (IEnumerable<ContractOperation>)Field(contract.Paths.Operations, "operations"))
            {
                Operation(outline, operation);
            }

            return outline.ToString();
        }
        catch (ContractNotSupportedException)
        {
            return "REFUSED\n";
        }
#pragma warning disable CA1031 // the outline reports any other failure by its name, as the Java outline does
        catch (Exception failed)
#pragma warning restore CA1031
        {
            return "FAILED " + failed.GetType().Name.Replace("Exception", string.Empty, StringComparison.Ordinal) + "\n";
        }
    }

    private static void Operation(StringBuilder outline, ContractOperation operation)
    {
        outline.Append("OP ").Append(operation.Operation.Value).Append('\n');
        var request = operation.Specification.Request;
        foreach (var parameter in (IEnumerable<KeyValuePair<string, SchemaSpecification>>)Field(request.Parameters, "parameters"))
        {
            outline.Append(" P ").Append(parameter.Key).Append(' ').Append(Schema(parameter.Value)).Append('\n');
        }

        outline.Append(" B ").Append(request.Body is { } body ? Schema(body) : "-").Append('\n');
        var responses = operation.Specification.Responses;
        var headers = (IDictionary)Field(Field(responses, "headers"), "byStatus");
        foreach (var response in (IEnumerable<ResponseSpecification>)Field(responses, "responses"))
        {
            outline.Append(" R ").Append(response.Status).Append(" media=[")
                .Append(string.Join(", ", response.MediaTypes().Select(media => media.Value))).Append("] headers=")
                .Append(Sorted(headers[response.Status])).Append('\n');
            if (response.Content() is { } content)
            {
                outline.Append("   C ").Append(content.MediaType.Value).Append(" examples=[")
                    .Append(string.Join(", ", ((IEnumerable<KeyValuePair<string, ExampleValue>>)Field(content.Body.Examples, "examples")).Select(example => example.Key + "=" + example.Value.Json)))
                    .Append("] ").Append(content.Body.Schema is { } schema ? Schema(schema) : "-").Append('\n');
            }
        }
    }

    private static string Schema(SchemaSpecification schema)
    {
        var type = schema.Structure.Type;
        var range = schema.Constraints.Range;
        var length = schema.Constraints.Length;
        var properties = schema.Structure.Members.Properties;
        var members = ((IEnumerable<KeyValuePair<string, SchemaSpecification>>)Field(properties, "byName")).Select(property => property.Key + ":" + Schema(property.Value));
        var parts = new List<string>
        {
            "t=" + (type.Declared.Name ?? "null"),
            "nul=" + (type.Declared.Nullable ? "true" : "false"),
            "f=" + (type.Format ?? "null"),
            "ex=" + (schema.Declared.Example?.Json ?? "-"),
            "en=[" + string.Join(", ", ((IEnumerable<ExampleValue>)Field(schema.Declared.Enumeration, "values")).Select(value => value.Json)) + "]",
            "min=" + Bound(range.Minimum),
            "max=" + Bound(range.Maximum),
            "mul=" + (range.MultipleOf?.ToPlainString() ?? "-"),
            "len=" + (length.Minimum?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-") + ".." + (length.Maximum?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"),
            "pat=" + (schema.Constraints.Pattern ?? "-"),
            "req=" + Sorted(Field(properties, "required")),
            "p={" + string.Join(",", members) + "}",
            "i=" + (schema.Structure.Members.Items is { } items ? Schema(items) : "-"),
        };
        return "{" + string.Join(' ', parts) + "}";
    }

    private static string Bound(NumericBound? bound) => bound is { } declared ? declared.Value.ToPlainString() + (declared.Exclusive ? "x" : string.Empty) : "-";

    private static string Sorted(object? names) => names is IEnumerable collection
        ? "[" + string.Join(", ", collection.Cast<object>().Select(name => name.ToString()!).Distinct().Order(StringComparer.Ordinal)) + "]"
        : "null";

    private static object Field(object target, string name)
    {
        var type = target.GetType();
        var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException(type + "." + name);
        return field.GetValue(target)!;
    }
}
