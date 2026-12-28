using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The index of a parameter of the path in the nominal call of an SDK (EP-007 AC-02), for each way a contract gives its
/// type; the table of the types and formats is that of KiotaIndexersTests. A value is written only when
/// the client sends the text of the example, the one the mock answers; otherwise the contract has no nominal call. That the
/// calls compile and that the mock answers them is proven with Kiota by SdkRepositoryProofTests.
/// </summary>
public sealed class NominalCallTests
{
    private const string Uuid = "7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a";

    [Theory]
    [InlineData("{ type: string }", "pay_31Fz9c", "\"pay_31Fz9c\"")]
    [InlineData("{ type: string, enum: [a, b] }", "a", "\"a\"")]
    [InlineData("{ description: any }", "a", "\"a\"")]
    [InlineData("{ allOf: [ { type: string, format: uuid } ] }", Uuid, "\"" + Uuid + "\"")]
    [InlineData("{ type: string, format: uuid }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ type: ['null', string], format: uuid }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ $ref: '#/components/schemas/Id' }", Uuid, "Guid.Parse(\"" + Uuid + "\")")]
    [InlineData("{ type: integer }", "-42", "-42")]
    public void A_parameter_of_the_path_is_written_as_the_indexer_of_Kiota_takes_it(string schema, string example, string index) =>
        Assert.Equal($".Items[{index}]", NominalCall.Of(Contract(Operation(schema, example)), KiotaSyntax.CSharp)?.Builder);

    [Theory]
    [InlineData("{ type: integer }", "pay_31Fz9c")]
    // The type of the indexer is not known for sure.
    [InlineData("{ type: [string, integer] }", "42")]
    [InlineData("{ type: array, items: { type: string } }", "a")]
    [InlineData("{ $ref: '#/components/schemas/Alias' }", Uuid)]
    [InlineData("{ anyOf: [{ type: integer }, { type: string }] }", "42")]
    [InlineData("{ oneOf: [{ type: integer }, { type: string }] }", "42")]
    public void A_parameter_no_value_is_safe_for_leaves_no_nominal_call(string schema, string example) =>
        Assert.Null(NominalCall.Of(Contract(Operation(schema, example)), KiotaSyntax.CSharp));

    [Fact]
    public void The_parameter_of_the_operation_wins_over_the_one_of_its_path() =>
        Assert.Equal($".Items[Guid.Parse(\"{Uuid}\")]", NominalCall.Of(Contract($$"""
              /items/{id}:
                parameters:
                  - { name: id, in: path, required: true, schema: { type: string }, examples: { nominal: { value: other } } }
            {{Get("{ type: string, format: uuid }", Uuid)}}
            """), KiotaSyntax.CSharp)?.Builder);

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
            """), KiotaSyntax.CSharp);

        Assert.Equal(called, call is not null);
    }

    [Theory]
    [InlineData("{ type: string }", "a\"b", ".items.by_id(\"a\\\"b\")")]
    [InlineData("{ type: integer }", "42", ".items.by_id(42)")]
    // Kiota writes no str there.
    [InlineData("{ type: string, format: uuid }", Uuid, null)]
    public void In_Python_a_parameter_is_given_by_a_method_of_its_name(string schema, string example, string? builder) =>
        Assert.Equal(builder, NominalCall.Of(Contract(Operation(schema, example)), KiotaSyntax.Python)?.Builder);

    [Theory]
    [InlineData("payment-methods", ".payment_methods")]
    [InlineData("paymentMethods", ".payment_methods")]
    [InlineData("payments", ".payments")]
    // A word of Python or of a request builder, a run of capitals, a dot: Kiota writes these its own way.
    [InlineData("import", null)]
    [InlineData("get", null)]
    [InlineData("APIKeys", null)]
    [InlineData("v1.0", null)]
    public void In_Python_a_segment_is_in_lower_case_or_leaves_no_nominal_call(string segment, string? builder) =>
        Assert.Equal(builder, KiotaSyntax.Python.Segment(segment));

    [Fact]
    public void In_Python_an_indexer_two_paths_name_differently_leaves_no_nominal_call() =>
        Assert.Null(KiotaSyntax.Python.Indexed(["id", "other"], KiotaIndexer.Text, "a"));

    [Fact]
    public void In_Python_a_parameter_named_by_a_reserved_word_leaves_no_nominal_call() =>
        Assert.Null(KiotaSyntax.Python.Indexed(["import"], KiotaIndexer.Text, "a"));

    [Theory]
    [InlineData("RefundRequest", "RefundRequest", "refund_request")]
    [InlineData("refund", "Refund", "refund")]
    public void In_Python_a_model_is_in_a_module_of_its_name(string schema, string model, string module)
    {
        Assert.Equal(model, KiotaSyntax.Python.Model(schema));
        Assert.Equal(module, PythonKiotaSyntax.ModuleOf(model));
    }

    [Theory]
    // A word of Python or of the generated code: Kiota writes the module otherwise.
    [InlineData("Import")]
    [InlineData("none")]
    [InlineData("BaseRequestBuilder")]
    public void In_Python_a_model_whose_module_is_a_reserved_word_leaves_no_nominal_call(string schema) => Assert.Null(KiotaSyntax.Python.Model(schema));

    [Theory]
    [InlineData("{ type: object, properties: { label: { type: string } } }", true)]
    [InlineData("{ properties: { label: { type: string } } }", true)]
    [InlineData("{ allOf: [ { $ref: '#/components/schemas/Named' } ] }", true)]
    // A choice, a list of values or nothing said: Kiota writes no plain class of it.
    [InlineData("{ oneOf: [ { $ref: '#/components/schemas/Named' } ] }", false)]
    [InlineData("{ type: object, anyOf: [ { $ref: '#/components/schemas/Named' } ] }", false)]
    [InlineData("{ enum: [a, b] }", false)]
    [InlineData("{ type: [object, 'null'] }", false)]
    [InlineData("{ description: any }", false)]
    // Made of others: one named, or fields of its own, else Kiota writes no class of this name.
    [InlineData("{ allOf: [ { $ref: '#/components/schemas/Named' }, { type: object, properties: { more: { type: string } } } ] }", true)]
    [InlineData("{ properties: { label: { type: string } }, allOf: [ { properties: { more: { type: string } } } ] }", true)]
    [InlineData("{ allOf: [ { type: object, properties: { label: { type: string } } } ] }", false)]
    [InlineData("{ allOf: [ { $ref: '#/components/schemas/Id' } ] }", false)]
    [InlineData("{ allOf: [ { $ref: '#/components/schemas/Nowhere' } ] }", false)]
    // A choice inside it, at any depth: its model does not read every value of it.
    [InlineData("{ properties: { label: { oneOf: [ { type: string }, { type: integer } ] } } }", false)]
    [InlineData("{ properties: { label: { type: [string, integer] } } }", false)]
    [InlineData("{ properties: { label: { type: [string, 'null'] } } }", true)]
    [InlineData("{ properties: { label: { type: array, items: { $ref: '#/components/schemas/Chosen' } } } }", false)]
    [InlineData("{ type: object, additionalProperties: { $ref: '#/components/schemas/Chosen' } }", false)]
    [InlineData("{ type: object, additionalProperties: true }", true)]
    [InlineData("{ properties: { inner: { $ref: '#/components/schemas/Item' } } }", true)]
    public void In_Python_an_answer_that_is_no_object_leaves_no_nominal_call(string component, bool called)
    {
        var contract = Contract(Operation("{ type: string }", "a")).Replace("Item: { type: object, properties: { label: { type: string } } }", "Item: " + component, StringComparison.Ordinal);

        Assert.Equal(called, NominalCall.Of(contract, KiotaSyntax.Python) is not null);
        Assert.NotNull(NominalCall.Of(contract, KiotaSyntax.CSharp));
    }

    [Theory]
    [InlineData("{ type: string }", "a\"b", ".items().byId(\"a\\\"b\").get")]
    [InlineData("{ type: integer }", "42", ".items().byId(42).get")]
    [InlineData("{ type: integer, format: int64 }", "42", ".items().byId(42L).get")]
    // Kiota writes a class of its own there.
    [InlineData("{ type: string, format: uuid }", Uuid, null)]
    public void In_Java_a_parameter_is_given_by_a_method_of_its_name(string schema, string example, string? call) =>
        Assert.Equal(call, NominalCall.Of(Contract(Operation(schema, example)), KiotaSyntax.Java) is { } nominal ? nominal.Builder + "." + nominal.Method : null);

    [Theory]
    [InlineData("payment-methods", ".paymentMethods()")]
    [InlineData("paymentMethods", ".paymentMethods()")]
    [InlineData("payments", ".payments()")]
    // A word of Java, of Object or of a request builder, a run of capitals, an underscore, a dot: Kiota writes these its own way.
    [InlineData("import", null)]
    [InlineData("get-class", null)]
    [InlineData("notify", null)]
    [InlineData("post", null)]
    [InlineData("APIKeys", null)]
    [InlineData("payment_methods", null)]
    [InlineData("v1.0", null)]
    public void In_Java_a_segment_is_a_method_or_leaves_no_nominal_call(string segment, string? builder) =>
        Assert.Equal(builder, KiotaSyntax.Java.Segment(segment));

    [Theory]
    [InlineData("id", "other")]
    [InlineData("import")]
    public void In_Java_an_indexer_named_differently_or_by_a_reserved_word_leaves_no_nominal_call(params string[] names) =>
        Assert.Null(KiotaSyntax.Java.Indexed(names, KiotaIndexer.Text, "a"));

    [Theory]
    [InlineData("RefundRequest", "RefundRequest")]
    [InlineData("refund", "Refund")]
    [InlineData("Import", null)]
    [InlineData("Object", null)]
    [InlineData("BaseRequestBuilder", null)]
    [InlineData("refund_request", null)]
    public void In_Java_a_model_is_named_by_its_schema_or_leaves_no_nominal_call(string schema, string? model) => Assert.Equal(model, KiotaSyntax.Java.Model(schema));

    [Theory]
    [InlineData("{ type: object, properties: { label: { type: string } } }", true)]
    [InlineData("{ enum: [a, b] }", false)]
    public void In_Java_an_answer_that_is_no_object_leaves_no_nominal_call(string component, bool called) =>
        Assert.Equal(called, NominalCall.Of(Contract(Operation("{ type: string }", "a")).Replace("Item: { type: object, properties: { label: { type: string } } }", "Item: " + component, StringComparison.Ordinal), KiotaSyntax.Java) is not null);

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
            Named: { type: object, properties: { name: { type: string } } }
            Chosen: { anyOf: [ { type: string }, { type: integer } ] }
            Item: { type: object, properties: { label: { type: string } } }
        """;
}
