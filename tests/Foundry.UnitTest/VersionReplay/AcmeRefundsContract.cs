using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.VersionReplay;

/// <summary>
/// acme-payments 2.4.1 as the traffic of test reads it, without any example so that no value comes from the contract:
/// refunds.create (<c>POST /refunds</c>) sends an iban, an amount (integer) and a reason (duplicate, fraudulent or
/// requested_by_customer) and answers 201 with the refund's id and status, or 422 with a code; payments.capture
/// (<c>POST /payments/{paymentId}/capture</c>) answers 200 with the payment's status.
/// </summary>
internal static class AcmeRefundsContract
{
    private static readonly MediaType Json = new("application/json");

    public static RestContract Contract()
    {
        var text = Scalar(SchemaType.Of("string"), EnumeratedValues.None());
        var reason = Scalar(SchemaType.Of("string"), new EnumeratedValues([
            new ExampleValue("\"duplicate\""), new ExampleValue("\"fraudulent\""), new ExampleValue("\"requested_by_customer\"")]));
        var refund = Object(("iban", text), ("amount", Scalar(SchemaType.Of("integer"), EnumeratedValues.None())), ("reason", reason));
        var create = new ContractOperation(
            new OperationKey("POST /refunds"),
            new OperationSpecification(
                new RequestSpecification(ParameterSpecifications.None(), refund),
                new ResponseSpecifications([JsonResponse("201", Object(("id", text), ("status", text))), JsonResponse("422", Object(("code", text)))])));
        var capture = new ContractOperation(
            new OperationKey("POST /payments/{paymentId}/capture"),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["paymentId"] = text }), (SchemaSpecification?)null),
                new ResponseSpecifications([JsonResponse("200", Object(("status", text)))])));
        return new RestContract(ApiIdentity.Of("acme-payments", "2.4.1"), new ContractPaths(new ContractOperations([create, capture])));
    }

    private static ResponseSpecification JsonResponse(string status, SchemaSpecification schema) =>
        ContentResponse.Of(status, new DeclaredContent(Json, new BodySpecification(schema, DeclaredExamples.None())));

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
