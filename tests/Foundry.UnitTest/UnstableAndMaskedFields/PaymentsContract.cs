using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.UnstableAndMaskedFields;

/// <summary>
/// Payments API 1.0 as the scenarios read it, without any example so that no value comes from the contract: reading a
/// payment answers its id, its status (PENDING or PAID), its createdAt (date-time) and its requestId (uuid); creating one
/// sends a customer (email in format email, name) and an IBAN and answers 201 with the payment's id and status.
/// Java: PaymentsContract.
/// </summary>
internal static class PaymentsContract
{
    private static readonly MediaType Json = new("application/json");

    public static RestContract Contract()
    {
        var text = Scalar(SchemaType.Of("string"), EnumeratedValues.None());
        var status = Scalar(SchemaType.Of("string"), new EnumeratedValues([new ExampleValue("\"PENDING\""), new ExampleValue("\"PAID\"")]));
        var payment = Object(
            ("id", text),
            ("status", status),
            ("createdAt", Scalar(new SchemaType("string", "date-time"), EnumeratedValues.None())),
            ("requestId", Scalar(new SchemaType("string", "uuid"), EnumeratedValues.None())));
        var customer = Object(("email", Scalar(new SchemaType("string", "email"), EnumeratedValues.None())), ("name", text));
        var order = Object(("customer", customer), ("iban", text));
        var created = Object(("id", text), ("status", status));
        var read = new ContractOperation(
            new OperationKey("GET /payments/{id}"),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["id"] = text }), (SchemaSpecification?)null),
                new ResponseSpecifications([JsonResponse("200", payment)])));
        var create = new ContractOperation(
            new OperationKey("POST /payments"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), order),
                new ResponseSpecifications([JsonResponse("201", created)])));
        return new RestContract(
            ApiIdentity.Of("Payments API", "1.0"), new ContractPaths(new ContractOperations([read, create]), new UnresolvedReferences([])));
    }

    private static ResponseSpecification JsonResponse(string status, SchemaSpecification schema) =>
        new(status, new DeclaredContent(Json, new BodySpecification(schema, DeclaredExamples.None())));

    private static SchemaSpecification Scalar(SchemaType type, EnumeratedValues values) =>
        new(new DeclaredValues(null, values), new SchemaStructure(type, SchemaMembers.None()));

    private static SchemaSpecification Object(params (string Name, SchemaSpecification Schema)[] properties) =>
        new(
            DeclaredValues.None(),
            new SchemaStructure(
                SchemaType.Of("object"),
                new SchemaMembers(
                    new Properties(properties.Select(property => KeyValuePair.Create(property.Name, property.Schema)), properties.Select(property => property.Name)),
                    null)));
}
