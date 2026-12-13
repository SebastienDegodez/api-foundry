using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.FieldDivergences;

/// <summary>
/// The contracts of the scenarios as the contract reader gives them to Test design: Order API 1.3, whose
/// <c>POST /orders</c> requires <c>customer</c> with <c>customer.id</c> and <c>customer.email</c> (an email), bounds
/// <c>total</c> between 0 and 100000 and answers 201 with a <c>status</c> among PENDING and PAID, declaring no response
/// header; whose <c>GET /orders/{orderId}</c> reads an order. Shop API 1.0, whose <c>POST /baskets</c> answers 201. The
/// OpenAPI reader is proven by the infrastructure tests.
/// </summary>
internal static class OrderContracts
{
    public static readonly ApiIdentity OrderApiIdentity = ApiIdentity.Of("Order API", "1.3");
    public static readonly ApiIdentity ShopApiIdentity = ApiIdentity.Of("Shop API", "1.0");

    public static RestContract OrderApi() => OrderApi([]);

    /// <summary>
    /// Order API 1.3 whose <c>POST /orders</c> also declares <c>metadata</c>, an object with that
    /// <c>additionalProperties</c> that declares the string <c>source</c> or no property, and <c>discount</c>, a number
    /// of minimum 0 and no maximum.
    /// </summary>
    public static RestContract OrderApiWithMetadataAndDiscount(AdditionalProperties additional, bool declaresSource)
    {
        KeyValuePair<string, SchemaSpecification>[] declared = declaresSource ? [new("source", Scalar("string", null))] : [];
        var metadata = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(declared, [], additional), null)));
        var discount = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("number"), SchemaMembers.None()),
            new SchemaConstraints(new NumericRange(NumericBound.Inclusive(0m), null), (string?)null));
        return OrderApi([new("metadata", metadata), new("discount", discount)]);
    }

    private static RestContract OrderApi(KeyValuePair<string, SchemaSpecification>[] extras)
    {
        var customer = Object([new("id", Scalar("string", null)), new("email", Scalar("string", "email"))], ["id", "email"]);
        var total = new SchemaSpecification(
            DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("number"), SchemaMembers.None()),
            new SchemaConstraints(new NumericRange(NumericBound.Inclusive(0m), NumericBound.Inclusive(100000m)), (string?)null));
        var order = Object([new("customer", customer), new("total", total), .. extras], ["customer"]);
        var status = new SchemaSpecification(
            new DeclaredValues(null, new EnumeratedValues([new ExampleValue("\"PENDING\""), new ExampleValue("\"PAID\"")])),
            new SchemaStructure(SchemaType.Of("string"), SchemaMembers.None()));
        var answered = Object([new("id", Scalar("string", null)), new("status", status)], ["id"]);
        var create = new ContractOperation(
            new OperationKey("POST /orders"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), order),
                new ResponseSpecifications([Json("201", answered), ContentResponse.Of("400", null)])));
        var read = new ContractOperation(
            new OperationKey("GET /orders/{orderId}"),
            new OperationSpecification(
                new RequestSpecification(
                    new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["orderId"] = Scalar("string", null) }),
                    (SchemaSpecification?)null),
                new ResponseSpecifications([Json("200", answered)])));
        return Contract(OrderApiIdentity, [create, read]);
    }

    /// <summary>A contract whose only operation is keyed without method nor path, so that comparing any call with it fails.</summary>
    public static RestContract Unmatchable(ApiIdentity api, string key) =>
        Contract(api, [new ContractOperation(
            new OperationKey(key),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), (SchemaSpecification?)null),
                new ResponseSpecifications([ContentResponse.Of("200", null)])))]);

    public static RestContract ShopApi() =>
        Contract(ShopApiIdentity, [new ContractOperation(
            new OperationKey("POST /baskets"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), (SchemaSpecification?)null),
                new ResponseSpecifications([Json("201", Object([], []))])))]);

    private static RestContract Contract(ApiIdentity api, ContractOperation[] operations) =>
        new(api, new ContractPaths(new ContractOperations(operations), new UnresolvedReferences([])));

    private static ResponseSpecification Json(string status, SchemaSpecification schema) =>
        ContentResponse.Of(status, new DeclaredContent(new MediaType("application/json"), new BodySpecification(schema, DeclaredExamples.None())));

    private static SchemaSpecification Scalar(string type, string? format) =>
        new(DeclaredValues.None(), new SchemaStructure(new SchemaType(type, format), SchemaMembers.None()));

    private static SchemaSpecification Object(KeyValuePair<string, SchemaSpecification>[] properties, string[] required) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties, required), null)));
}
