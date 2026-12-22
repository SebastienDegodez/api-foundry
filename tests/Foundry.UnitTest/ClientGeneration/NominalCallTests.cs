using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The index of a parameter of the path in the nominal call of an SDK (EP-007 AC-02), for each type of indexer the pinned Kiota
/// writes, read from the code it generates with and without <c>--exclude-backward-compatible</c>. A value is written only when
/// the client sends the text of the example, the one the mock answers; otherwise the contract has no nominal call. That the
/// calls compile and that the mock answers them is proven with Kiota by SdkRepositoryProofTests.
/// </summary>
public sealed class NominalCallTests
{
    private const string Uuid = "7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a";

    [Theory]
    [InlineData("{ type: string }", "pay_31Fz9c", "\"pay_31Fz9c\"")]
    [InlineData("{ type: string }", "42", "\"42\"")]
    [InlineData("{ type: string, format: email }", "a@acme.test", "\"a@acme.test\"")]
    [InlineData("{ type: string, format: int64 }", "42", "\"42\"")]
    [InlineData("{ type: string, enum: [a, b] }", "a", "\"a\"")]
    [InlineData("{ description: any }", "a", "\"a\"")]
    [InlineData("{ allOf: [ { type: string, format: uuid } ] }", Uuid, "\"" + Uuid + "\"")]
    [InlineData("{ type: string, format: uuid }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ type: string, format: UUID }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ format: uuid }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ type: ['null', string], format: uuid }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ $ref: '#/components/schemas/Id' }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ type: string, format: date }", "2026-12-21", "new global::Microsoft.Kiota.Abstractions.Date(2026, 12, 21)")]
    [InlineData("{ type: string, format: time }", "10:05:00", "new global::Microsoft.Kiota.Abstractions.Time(10, 5, 0)")]
    [InlineData("{ type: integer }", "-42", "-42")]
    [InlineData("{ type: integer, format: int32 }", "2147483647", "2147483647")]
    [InlineData("{ type: integer, format: int64 }", "2147483648", "2147483648")]
    [InlineData("{ type: number, format: int32 }", "42", "42")]
    [InlineData("{ type: number, format: int16 }", "42", "42")]
    [InlineData("{ type: number, format: int64 }", "2147483648", "2147483648")]
    [InlineData("{ type: number }", "12.5", "12.5D")]
    [InlineData("{ type: number, format: double }", "-3", "-3D")]
    [InlineData("{ type: number, format: float }", "0.1", "0.1F")]
    [InlineData("{ type: number, format: decimal }", "450.25", "450.25M")]
    [InlineData("{ type: boolean }", "true", "true")]
    [InlineData("{ type: boolean }", "false", "false")]
    public void A_parameter_of_the_path_is_written_as_the_indexer_of_Kiota_takes_it(string schema, string example, string index) =>
        Assert.Equal($".Items[{index}]", NominalCall.Of(Contract(Operation(schema, example)))?.Builder);

    [Theory]
    // Not a value of the type.
    [InlineData("{ type: string, format: uuid }", "pay_31Fz9c")]
    [InlineData("{ type: string, format: date }", "tomorrow")]
    [InlineData("{ type: string, format: time }", "noon")]
    [InlineData("{ type: integer }", "pay_31Fz9c")]
    [InlineData("{ type: integer }", "2147483648")]
    [InlineData("{ type: integer, format: uint64 }", "2147483648")]
    [InlineData("{ type: integer, format: int64 }", "9223372036854775808")]
    [InlineData("{ type: number }", "twelve")]
    [InlineData("{ type: boolean }", "yes")]
    // The client would send another text than the example: the mock would not answer.
    [InlineData("{ type: string, format: uuid }", "7B0A6C1E-3F52-4D18-9C40-1F2E3D4C5B6A")]
    [InlineData("{ type: string, format: uuid }", "7b0a6c1e3f524d189c401f2e3d4c5b6a")]
    [InlineData("{ type: string, format: time }", "10:05:00Z")]
    [InlineData("{ type: integer }", "007")]
    [InlineData("{ type: number }", "12.50")]
    [InlineData("{ type: number }", "1E+21")]
    [InlineData("{ type: number }", "NaN")]
    [InlineData("{ type: number, format: float }", "16777217")]
    [InlineData("{ type: number, format: decimal }", "450.250")]
    [InlineData("{ type: boolean }", "True")]
    [InlineData("{ type: string, format: date-time }", "2026-12-21T10:05:00Z")]
    [InlineData("{ type: string, format: duration }", "PT5M")]
    // Kiota cannot send a byte or bytes in a path.
    [InlineData("{ type: string, format: byte }", "AQID")]
    [InlineData("{ type: string, format: binary }", "AQID")]
    [InlineData("{ type: string, format: base64url }", "AQID")]
    [InlineData("{ type: integer, format: int8 }", "12")]
    [InlineData("{ type: number, format: uint8 }", "12")]
    // The type of the indexer is not known for sure.
    [InlineData("{ format: int64 }", "42")]
    [InlineData("{ type: [string, integer] }", "42")]
    [InlineData("{ type: array, items: { type: string } }", "a")]
    [InlineData("{ $ref: '#/components/schemas/Alias' }", Uuid)]
    [InlineData("{ anyOf: [{ type: integer }, { type: string }] }", "42")]
    [InlineData("{ oneOf: [{ type: integer }, { type: string }] }", "42")]
    public void A_parameter_no_value_is_safe_for_leaves_no_nominal_call(string schema, string example) =>
        Assert.Null(NominalCall.Of(Contract(Operation(schema, example))));

    [Fact]
    public void The_parameter_of_the_operation_wins_over_the_one_of_its_path() =>
        Assert.Equal($".Items[Guid.Parse(\"{Uuid}\")]", NominalCall.Of(Contract($$"""
              /items/{id}:
                parameters:
                  - { name: id, in: path, required: true, schema: { type: string }, examples: { nominal: { value: other } } }
            {{Get("{ type: string, format: uuid }", Uuid)}}
            """))?.Builder);

    [Theory]
    [InlineData("/items/{id}/lines", "{ type: string }", false)]
    [InlineData("/items/{other}/lines", "{ type: string }", false)]
    [InlineData("/items/{id}/lines", "{ type: string, format: uuid }", true)]
    [InlineData("/orders/{id}", "{ type: string }", true)]
    [InlineData("/items", "{ type: string }", true)]
    public void A_parameter_the_paths_of_one_indexer_type_differently_leaves_no_nominal_call(string path, string schema, bool called)
    {
        var name = path.Contains("{other}", StringComparison.Ordinal) ? "other" : "id";
        var call = NominalCall.Of(Contract($$"""
            {{Operation("{ type: string, format: uuid }", Uuid)}}
              {{path}}:
                delete:
                  parameters:
                    - { name: {{name}}, in: path, required: true, schema: {{schema}} }
                  responses: { "204": { description: Deleted. } }
            """));

        Assert.Equal(called, call is not null);
    }

    private static string Operation(string schema, string example) => "  /items/{id}:\n" + Get(schema, example);

    private static string Get(string schema, string example) => $$"""
            get:
              operationId: items.get
              parameters:
                - name: id
                  in: path
                  required: true
                  schema: {{schema}}
                  examples: { nominal: { value: {{example}} } }
              responses:
                "200":
                  description: The item.
                  content:
                    application/json:
                      schema: { $ref: "#/components/schemas/Item" }
                      examples: { nominal: { value: { label: a } } }
        """;

    private static string Contract(string paths) => $$"""
        openapi: 3.1.0
        info: { title: acme-items, version: "1.0" }
        paths:
        {{paths}}
        components:
          schemas:
            Id: { type: string, format: uuid }
            Alias: { $ref: "#/components/schemas/Id" }
            Item: { type: object, properties: { label: { type: string } } }
        """;
}
