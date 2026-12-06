using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Foundry.UnitTest.OpenApi;

/// <summary>
/// A hostile contract is refused, quickly, instead of hanging or ending the process: a chain of thousands of schemas that
/// reference one another (Java overflows its stack around three thousand), a dense graph of references, nesting thousands deep.
/// The contracts are generated here from a small template, not kept as files. The dense graph is also a reader probe
/// (<c>reader-probes/dense31-5.yaml</c>); the refusal of the others is the one of <c>ReadingLimits</c>.
/// </summary>
public sealed class ReadingLimitsTests
{
    private const string Header = "info: {title: Limits, version: '1'}\npaths:\n  /a:\n    get:\n      responses:\n        '200':\n          description: ok\n          content:\n            application/json:\n";

    [Theory]
    [InlineData("3.1.0", 3000)]
    [InlineData("3.0.3", 20000)]
    public void RefusesAChainOfSchemas(string version, int length)
    {
        var contract = new StringBuilder("openapi: ").Append(version).Append('\n').Append(Header)
            .Append("              schema: {$ref: '#/components/schemas/S0'}\ncomponents:\n  schemas:\n");
        for (var at = 0; at < length; at++)
        {
            contract.Append(CultureInfo.InvariantCulture, $"    S{at}:\n      type: object\n");
            if (at < length - 1)
            {
                contract.Append(CultureInfo.InvariantCulture, $"      properties:\n        n: {{$ref: '#/components/schemas/S{at + 1}'}}\n");
            }
        }

        AssertRefusedQuickly(contract.ToString());
    }

    [Theory]
    [InlineData("3.0.3")]
    [InlineData("3.1.0")]
    public void RefusesNestingThousandsDeep(string version)
    {
        var contract = "openapi: " + version + "\n" + Header + "              schema: "
            + string.Concat(Enumerable.Repeat("{type: object, properties: {a: ", 20000)) + "{type: string}" + string.Concat(Enumerable.Repeat("}}", 20000)) + "\n";
        AssertRefusedQuickly(contract);
    }

    [Fact]
    public void RefusesNestedArraysAsExample()
    {
        var contract = "openapi: 3.0.3\n" + Header + "              schema: {type: string}\n              example: " + new string('[', 20000) + new string(']', 20000) + "\n";
        AssertRefusedQuickly(contract);
    }

    private static void AssertRefusedQuickly(string contract)
    {
        var clock = Stopwatch.StartNew();
        var outline = OpenApiOutline.Of(contract, "limits.yaml");
        Assert.Equal("REFUSED\n", outline);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), "refused after " + clock.Elapsed);
    }
}
