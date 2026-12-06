using System.Globalization;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.Yaml;

/// <summary>
/// YAML 1.2's core schema, shared by every YAML reader (<see cref="CoreSchemaScalar"/>): the type of a scalar from its tag,
/// its style and its spelling, and the value it holds.
/// </summary>
public sealed class CoreSchemaScalarTests
{
    [Theory]
    [InlineData("", "Null", null)]
    [InlineData("~", "Null", null)]
    [InlineData("null", "Null", null)]
    [InlineData("Null", "Null", null)]
    [InlineData("NULL", "Null", null)]
    [InlineData("nULL", "String", null)]
    [InlineData("true", "Boolean", "True")]
    [InlineData("True", "Boolean", "True")]
    [InlineData("TRUE", "Boolean", "True")]
    [InlineData("false", "Boolean", "False")]
    [InlineData("False", "Boolean", "False")]
    [InlineData("FALSE", "Boolean", "False")]
    [InlineData("tRUE", "String", null)]
    [InlineData("yes", "String", null)]
    [InlineData("0", "Integer", "0")]
    [InlineData("42", "Integer", "42")]
    [InlineData("+42", "Integer", "42")]
    [InlineData("-42", "Integer", "-42")]
    [InlineData("007", "Integer", "7")]
    [InlineData("0o17", "Integer", "15")]
    [InlineData("0o777777777777777777777", "Integer", "9223372036854775807")]
    [InlineData("0o1000000000000000000000", "Integer", null)]
    [InlineData("0x1F", "Integer", "31")]
    [InlineData("0x1f", "Integer", "31")]
    [InlineData("0x7fffffffffffffff", "Integer", "9223372036854775807")]
    [InlineData("0x8000000000000000", "Integer", null)]
    [InlineData("9223372036854775808", "Integer", null)]
    [InlineData("0o19", "String", null)]
    [InlineData("0x1G", "String", null)]
    [InlineData("0x", "String", null)]
    [InlineData("0o", "String", null)]
    [InlineData("-0x1F", "String", null)]
    [InlineData("1_000", "String", null)]
    [InlineData("1.5", "Float", "1.5")]
    [InlineData("-2.5E-3", "Float", "-0.0025")]
    [InlineData("1e5", "Float", "100000")]
    [InlineData("1.", "Float", "1")]
    [InlineData(".5", "Float", "0.5")]
    [InlineData("+.5", "Float", "0.5")]
    [InlineData("1e400", "Float", "Infinity")]
    [InlineData(".inf", "Float", "Infinity")]
    [InlineData(".Inf", "Float", "Infinity")]
    [InlineData(".INF", "Float", "Infinity")]
    [InlineData("+.inf", "Float", "Infinity")]
    [InlineData("+.Inf", "Float", "Infinity")]
    [InlineData("+.INF", "Float", "Infinity")]
    [InlineData("-.inf", "Float", "-Infinity")]
    [InlineData("-.Inf", "Float", "-Infinity")]
    [InlineData("-.INF", "Float", "-Infinity")]
    [InlineData(".nan", "Float", "NaN")]
    [InlineData(".NaN", "Float", "NaN")]
    [InlineData(".NAN", "Float", "NaN")]
    [InlineData(".iNF", "String", null)]
    [InlineData("-.nan", "String", null)]
    [InlineData("Infinity", "String", null)]
    [InlineData("NaN", "String", null)]
    [InlineData("1e", "String", null)]
    [InlineData(".", "String", null)]
    [InlineData("1-2", "String", null)]
    [InlineData("'null'", "String", null)]
    [InlineData("\"true\"", "String", null)]
    [InlineData("'42'", "String", null)]
    [InlineData("'.inf'", "String", null)]
    [InlineData("''", "String", null)]
    [InlineData("|\n  42", "String", null)]
    [InlineData("!!str null", "String", null)]
    [InlineData("!!str 42", "String", null)]
    [InlineData("! true", "String", null)]
    [InlineData("!local 42", "String", null)]
    [InlineData("!!null x", "Null", null)]
    [InlineData("!!bool 'false'", "Boolean", "False")]
    [InlineData("!!bool yes", "Boolean", null)]
    [InlineData("!!int '3'", "Integer", "3")]
    [InlineData("!!int soon", "Integer", null)]
    [InlineData("!!float '1.5'", "Float", "1.5")]
    [InlineData("!!float 3", "Float", "3")]
    [InlineData("!!float Infinity", "Float", null)]
    public void A_scalar_is_typed_by_the_core_schema(string written, string type, string? value)
    {
        var scalar = Scalar(written);

        var typed = CoreSchemaScalar.TypeOf(scalar);

        Assert.Equal(type, typed.ToString());
        Assert.Equal(value, typed switch
        {
            CoreSchemaType.Boolean => CoreSchemaScalar.Boolean(scalar.Value!)?.ToString(),
            CoreSchemaType.Integer => CoreSchemaScalar.Integer(scalar.Value!)?.ToString(CultureInfo.InvariantCulture),
            CoreSchemaType.Float => CoreSchemaScalar.Float(scalar.Value!)?.ToString(CultureInfo.InvariantCulture),
            _ => null,
        });
    }

    private static YamlScalarNode Scalar(string written)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader("value: " + written + "\n"));
        return (YamlScalarNode)((YamlMappingNode)stream.Documents[0].RootNode).Children[new YamlScalarNode("value")];
    }
}
