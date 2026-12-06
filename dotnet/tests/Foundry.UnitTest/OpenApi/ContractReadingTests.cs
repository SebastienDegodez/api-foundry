namespace Foundry.UnitTest.OpenApi;

/// <summary>
/// What the contract reader hands to the comparison with traffic, asserted on the contract itself (the comparison of calls is not
/// ported yet): nullable fields, the parameters an example gives values to, and the response headers by status. Port of
/// <c>NullableFieldsTest</c>, <c>ParameterPlacesTest</c> and <c>DeclaredResponseHeadersTest</c>.
/// </summary>
public sealed class ContractReadingTests
{
    private const string Parameters = """
        openapi: 3.0.3
        info:
          title: Order API
          version: "1.3"
        paths:
          /orders/{id}:
            parameters:
              - {name: id, in: path, required: true, schema: {type: string}}
              - {name: size, in: query, schema: {type: string}}
            get:
              parameters:
                - {name: id, in: header, schema: {type: integer}}
                - {name: id, in: query, schema: {type: boolean}}
                - {name: session, in: cookie, schema: {type: string}}
                - {name: size, in: query, schema: {type: integer}}
              responses:
                "200":
                  description: found
        """;

    private const string Headers = """
        openapi: 3.0.3
        info:
          title: Order API
          version: "1.3"
        paths:
          /orders:
            post:
              responses:
                "201":
                  description: created
                  headers:
                    X-Order-Version:
                      schema:
                        type: string
                4XX:
                  description: refused
                  headers:
                    X-Refusal:
                      schema:
                        type: string
        """;

    [Theory]
    [InlineData("3.0.3", "{type: string, nullable: true}", "true")]
    [InlineData("3.1.0", "{type: [string, \"null\"]}", "true")]
    [InlineData("3.0.3", "{type: string}", "false")]
    [InlineData("3.1.0", "{type: string}", "false")]
    public void AFieldIsNullableWhenTheContractSaysSo(string version, string schema, string nullable)
    {
        var contract = $$"""
            openapi: {{version}}
            info:
              title: Order API
              version: "1.3"
            paths:
              /orders:
                get:
                  responses:
                    "200":
                      description: found
                      content:
                        application/json:
                          schema:
                            type: object
                            properties:
                              status: {{schema}}
            """;

        Assert.Contains("p={status:{t=string nul=" + nullable + " ", OpenApiOutline.Of(contract, "order-api.yaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyPathAndQueryParametersAreExampleParametersAnOperationsReplacingItsPathItems()
    {
        var parameters = OpenApiOutline.Of(Parameters, "order-api.yaml").Split('\n').Where(line => line.StartsWith(" P ", StringComparison.Ordinal)).ToList();

        // The path item's id (path) stays: neither the header nor the query parameter of the same name takes its place; the
        // operation's size replaces the path item's; the cookie is no example parameter.
        Assert.Equal(2, parameters.Count);
        Assert.StartsWith(" P id {t=string ", parameters[0], StringComparison.Ordinal);
        Assert.StartsWith(" P size {t=integer ", parameters[1], StringComparison.Ordinal);
    }

    [Fact]
    public void AResponseDeclaresItsOwnHeadersByStatusInLowerCase()
    {
        var responses = OpenApiOutline.Of(Headers, "order-api.yaml").Split('\n').Where(line => line.StartsWith(" R ", StringComparison.Ordinal)).ToList();

        Assert.Equal([" R 201 media=[] headers=[x-order-version]", " R 4XX media=[] headers=[x-refusal]"], responses);
    }
}
